# Chrome拡張機能「ホバー翻訳」詳細設計書

本ドキュメントは、システム仕様書（[spec.md](file:///D:/programming/repos/ChromeExtension/HoverTrans/doc/spec.md)）に基づき、F# + Fable で実装する各モジュールの型定義、状態遷移、インターフェース、テスト方針の詳細を記述します。

---

## 1. モジュール構成と依存関係

各モジュールは以下の関係で構成されます。依存関係の下流から実装・テストを行います。

```mermaid
graph TD
    Domain[Domain.fs] --> Logic[Logic.fs]
    Domain --> DomUtils[DomUtils.fs]
    Domain --> Translation[Translation.fs]
    Logic --> ContentScript[ContentScript.fs]
    DomUtils --> ContentScript
    Translation --> ContentScript
```

---

## 2. ドメインモデルの拡張定義 (`Domain.fs`)

仕様書に定義されている `AppState` 等の型に加え、状態遷移を発生させる `Event` 型を定義します。

```fsharp
module Domain

// 翻訳対象の抽出粒度
type TargetUnit =
    | Sentence
    | Paragraph

// 拡張機能のユーザー設定
type ExtensionConfig = {
    HoverDelayMs: int
    Unit: TargetUnit
}

// 画面上のテキスト位置および内容情報
type TextTarget = {
    OriginalText: string
    ClientX: float
    ClientY: float
    BoundingRect: float * float * float * float // left, top, width, height (DOMRect)
}

// 翻訳処理のエラー状態
type TranslationError =
    | NetworkError of string
    | SameLanguage // 原文と訳文が同一、または不要判定

// アプリケーションの状態遷移モデル
type AppState =
    | Idle
    | Hovering of target: TextTarget * timerId: int
    | Translating of target: TextTarget * abortController: obj
    | Displaying of target: TextTarget * translatedText: string
    | Error of error: TranslationError

// 状態遷移をトリガーするイベント定義
type Event =
    | MouseOverText of target: TextTarget
    | MouseMoveText of target: TextTarget
    | MouseLeave
    | HoverTimeout of target: TextTarget
    | TranslationSuccess of target: TextTarget * translatedText: string
    | TranslationFailure of error: TranslationError
```

---

## 3. 状態遷移ロジック (`Logic.fs`)

### 3.1. `update` 関数の仕様
純粋関数として設計し、現在の `AppState` と発生した `Event`、現在の `ExtensionConfig` から、**「次に遷移すべき状態」**および**「実行すべき副作用コマンドのリスト（Cmd list）」**のペアを返します。これにより、副作用を実行する環境（ContentScriptなど）からロジックを完全に分離します。

Fable 環境で利用しやすいよう、Elmアーキテクチャ（TEA）風のパターンを採用します。

```fsharp
module Logic

open Domain

// 副作用を表すコマンド型
type Cmd =
    | None
    | StartTimer of target: TextTarget * delayMs: int
    | CancelTimer of timerId: int
    | StartTranslation of target: TextTarget
    | CancelTranslation of abortController: obj
    | ShowTooltip of target: TextTarget * text: string
    | HideTooltip

// update 関数の定義
val update : AppState -> Event -> ExtensionConfig -> AppState * Cmd list
```

### 3.2. 状態遷移マトリクス

| 現在の状態 | 受信イベント | 次の状態 | 実行するコマンド (`Cmd`) | 備考 |
| :--- | :--- | :--- | :--- | :--- |
| **Idle** | `MouseOverText(target)` | `Hovering(target, dummyTimerId)` | `StartTimer(target, delayMs)` | タイマーを開始（タイマーIDは副作用側で生成） |
| **Idle** | 上記以外 | `Idle` | `None` | 無視 |
| **Hovering(target, tId)** | `MouseLeave` | `Idle` | `CancelTimer(tId)` | ホバー中のキャンセル |
| **Hovering(target, tId)** | `MouseMoveText(newTarget)` | `Hovering(newTarget, dummyTimerId)` | `CancelTimer(tId)` + `StartTimer(newTarget)` | ホバー対象の変更。タイマー再開始 |
| **Hovering(target, tId)** | `HoverTimeout(t)` | `Translating(t, dummyController)` | `StartTranslation(t)` | タイマー満了、翻訳開始 |
| **Translating(target, ac)** | `MouseLeave` | `Idle` | `CancelTranslation(ac)` | 翻訳中のキャンセル |
| **Translating(target, ac)** | `TranslationSuccess(t, text)` | `Displaying(t, text)` | `ShowTooltip(t, text)` | 翻訳成功、ツールチップ表示 |
| **Translating(target, ac)** | `TranslationFailure(err)` | `Error(err)` | `HideTooltip` | 翻訳失敗。サイレントに隠す |
| **Displaying(target, text)**| `MouseLeave` | `Idle` | `HideTooltip` | 表示中のマウスアウト |
| **Displaying(target, text)**| `MouseOverText(newTarget)` | `Hovering(newTarget, dummyTimerId)`| `HideTooltip` + `StartTimer(newTarget)` | 表示中から新しいテキストへホバー |
| **Error(err)** | `MouseOverText(newTarget)`| `Hovering(newTarget, dummyTimerId)`| `StartTimer(newTarget)` | エラー状態からの復帰 |
| **Error(err)** | `MouseLeave` | `Idle` | `None` | |

---

## 4. 副作用モジュールの設計

### 4.1. `DomUtils.fs` (DOM操作)
*   **テキスト抽出ロジック (`extractTextTarget`)**:
    *   `document.elementFromPoint(clientX, clientY)` を利用し、カーソル位置のDOM要素を取得。
    *   取得した要素の `innerText` に対して、設定に応じたテキスト境界抽出（Sentence または Paragraph）を行う。
    *   **Sentence抽出**: 正規表現 `/[^.!?。！？]+[.!?。！？]*/g` 等を用いてテキストを分割し、カーソル位置の文字が含まれるセンテンスを特定する。
*   **ツールチップ描画 (`renderTooltip` / `removeTooltip`)**:
    *   `id="hover-trans-tooltip"` の `div` を作成または再利用する。
    *   `position: fixed; z-index: 2147483647;` とし、マウスの座標 `ClientX`, `ClientY` の右下に配置。
    *   ウィンドウ境界の判定を行い、右端または下端をオーバーした場合は、カーソルの左上に反転配置する。

### 4.2. `Translation.fs` (翻訳API通信)
*   `fetchTranslation` 関数を提供。
*   初期状態ではモックとして `https://api.exchangerate.host/` 等の無料REST APIもしくは単純な `fetch` / 遅延 Promise を用い、一定時間後に固定のダミー翻訳結果を返すようにする。
*   `AbortController` をサポートし、リクエストの途中で `abort()` が呼ばれた場合は非同期処理を安全に中断する。

---

## 5. テスト設計

`Logic.fs` の `update` 関数は副作用を持たないため、純粋なF#ユニットテスト（xUnit + FsUnit）で網羅的にテストします。

### 5.1. テストエビデンスとカバレッジレポートの出力定義

堅牢なテスト運用のために、以下のテスト実行エビデンスとカバレッジレポートの出力を定義します。

*   **テスト結果エビデンス (TRX形式)**:
    *   `.NET CLI` の標準テスト結果出力を用いて、テスト成功・失敗のエビデンスを作成します。
    *   コマンド: `dotnet test --logger "trx;LogFileName=test-results.trx" --results-directory ./test-results`
    *   出力先: `test/test-results/test-results.trx`
*   **カバレッジ測定 (Coverlet)**:
    *   `coverlet.collector` パッケージを利用し、テスト実行時のコードカバレッジを測定します。
    *   フォーマット: `cobertura`
    *   コマンド: `dotnet test --collect:"XPlat Code Coverage" --results-directory ./test-results`
*   **カバレッジレポート生成 (ReportGenerator)**:
    *   dotnetツール `dotnet-reportgenerator-globaltool` を使用し、測定した `coverage.cobertura.xml` からHTML形式のカバレッジレポートを生成します。
    *   コマンド:
        ```bash
        dotnet reportgenerator -reports:"test/test-results/**/coverage.cobertura.xml" -targetdir:"test/test-results/coverage-report" -reporttypes:Html
        ```
    *   出力先: `test/test-results/coverage-report/index.html` (ブラウザで確認可能)
*   **カバレッジ目標基準**:
    *   純粋状態遷移ロジック（`Logic.fs`）: **ラインカバレッジ 90% 以上、かつブランチカバレッジ 90% 以上**。

### 5.2. 2-2 で作成するテストケース (Test First)
1.  **Idle 状態のテスト**
    *   `MouseOverText` イベントで、`Hovering` 状態に遷移し、`StartTimer` コマンドが返されること。
    *   その他のイベントでは、`Idle` 状態を維持し、`None` コマンドが返されること。
2.  **Hovering 状態のテスト**
    *   `MouseLeave` イベントで、`Idle` 状態に遷移し、`CancelTimer` コマンドが返されること。
    *   `MouseMoveText` イベントで、新しいターゲットでの `Hovering` に遷移し、旧タイマーの `CancelTimer` と新タイマーの `StartTimer` コマンドが返されること。
    *   `HoverTimeout` イベントで、`Translating` 状態に遷移し、`StartTranslation` コマンドが返されること。
3.  **Translating 状態のテスト**
    *   `MouseLeave` イベントで、`Idle` 状態に遷移し、`CancelTranslation` コマンドが返されること。
    *   `TranslationSuccess` イベントで、`Displaying` 状態に遷移し、`ShowTooltip` コマンドが返されること.
    *   `TranslationFailure` イベントで、`Error` 状態に遷移し、`HideTooltip` コマンドが返されること。
4.  **Displaying 状態のテスト**
    *   `MouseLeave` イベントで、`Idle` 状態に遷移し、`HideTooltip` コマンドが返されること。
    *   `MouseOverText` イベントで、`Hovering` 状態に遷移し、`HideTooltip` と `StartTimer` が返されること。

### 5.3. ソースコードとテストコードの対比表

本プロジェクトにおける主要なソースファイル（プロダクションコード）と、それを検証するテストコード・手法の対比表です。

| ソースファイル | テストファイル / 検証対象 | 検証方法・アプローチ | 主要なテスト・検証項目 |
| :--- | :--- | :--- | :--- |
| **`src/Domain.fs`**<br>(ドメイン型定義) | [test/LogicTests.fs](file:///D:/programming/repos/ChromeExtension/HoverTrans/test/LogicTests.fs) | 間接的コンパイル・結合検証 | 状態モデル (`AppState`)、イベント (`Event`)、設定モデル (`ExtensionConfig`) が型安全に機能していることの検証。 |
| **`src/Logic.fs`**<br>(純粋状態遷移ロジック) | [test/LogicTests.fs](file:///D:/programming/repos/ChromeExtension/HoverTrans/test/LogicTests.fs) | xUnit ユニットテスト (TDD)<br>※カバレッジ目標 90% 以上 | `update` 関数の各状態 (`Idle`, `Hovering`, `Translating`, `Displaying`, `Error`) における全イベント応答と発行コマンド (`Cmd list`) の正確性。 |
| **`src/DomUtils.fs`**<br>(DOM操作・UI描画) | `dist/content.js` のブラウザ検証 | Chrome上での手動結合検証 | `caretRangeFromPoint` によるホバー位置からの文 (Sentence) 切り出し精度、ツールチップ配置とはみ出し座標補正ロジックの動作確認。 |
| **`src/Translation.fs`**<br>(翻訳通信ロジック) | `dist/content.js` のブラウザ検証 | MyMemory API を用いた実通信・キャンセル動作検証 | 外部API呼び出しの成否、同一言語 (日本語) 判定 (`SameLanguage` エラー)、`AbortController` による通信キャンセルが正常に動くことの確認。 |
| **`src/Options.fs`**<br>(設定画面ロジック) | `dist/options.html` のブラウザ検証 | Chromeの設定ページ上での手動検証 | `chrome.storage.sync` を用いた設定値（ホバー待機ミリ秒・抽出単位）の読み込み・保存処理、および保存ボタンのマイクロインタラクション。 |
| **`src/ContentScript.fs`**<br>(結合・エントリーポイント) | `dist/content.js` のブラウザ検証 | Chrome上でのタブ内ライフサイクル検証 | 各DOMイベント監視と `dispatch` メインループの結合、実行コマンド (`executeCmd`) に伴う副作用の処理、`chrome.storage` 設定変更の動的リアルタイム同期。 |
