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

// 優先する翻訳API
type TranslationApi =
    | BuiltInAi
    | MyMemory

// 翻訳対象の抽出粒度
type TargetUnit =
    | Sentence
    | Paragraph

// 拡張機能のユーザー設定
type ExtensionConfig = {
    HoverDelayMs: int
    Unit: TargetUnit
    PreferredApi: TranslationApi
    MyMemoryEmail: string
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
    | SelectedTranslating of target: TextTarget * abortController: obj // テキスト選択翻訳中
    | SelectedDisplaying of target: TextTarget * translatedText: string // テキスト選択結果表示中
    | Error of error: TranslationError

// 状態遷移をトリガーするイベント定義
type Event =
    | MouseOverText of target: TextTarget
    | MouseMoveText of target: TextTarget
    | MouseLeave
    | HoverTimeout of target: TextTarget
    | TranslationSuccess of target: TextTarget * translatedText: string
    | TranslationFailure of error: TranslationError
    | TextSelected of target: TextTarget // テキストが選択された場合
    | SelectionCleared // テキスト選択が解除された場合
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
    | ShowTooltip of target: TextTarget * text: string * isSelection: bool
    | ShowErrorTooltip of target: TextTarget * message: string * isSelection: bool
    | HideTooltip

// update 関数の定義
val update : AppState -> Event -> ExtensionConfig -> AppState * Cmd list
```

### 3.2. 状態遷移マトリクス

| 現在の状態 | 受信イベント | 次の状態 | 実行するコマンド (`Cmd`) | 備考 |
| :--- | :--- | :--- | :--- | :--- |
| **全状態** | `TextSelected(target)` | `SelectedTranslating(target, dummyController)` | (前状態の) `CancelTimer`/`CancelTranslation`/`HideTooltip` + `StartTranslation(target)` | 選択翻訳を最優先で開始 |
| **Idle** | `MouseOverText(target)` | `Hovering(target, dummyTimerId)` | `StartTimer(target, delayMs)` | タイマーを開始（タイマーIDは副作用側で生成） |
| **Idle** | 上記以外 | `Idle` | `None` | 無視 |
| **Hovering(target, tId)** | `MouseLeave` | `Idle` | `CancelTimer(tId)` | ホバー中のキャンセル |
| **Hovering(target, tId)** | `MouseMoveText(newTarget)` | `Hovering(newTarget, dummyTimerId)` | `CancelTimer(tId)` + `StartTimer(newTarget)` | ホバー対象の変更。タイマー再開始 |
| **Hovering(target, tId)** | `HoverTimeout(t)` | `Translating(t, dummyController)` | `StartTranslation(t)` | タイマー満了、翻訳開始 |
| **Translating(target, ac)** | `MouseLeave` | `Idle` | `CancelTranslation(ac)` | 翻訳中のキャンセル |
| **Translating(target, ac)** | `TranslationSuccess(t, text)` | `Displaying(t, text)` | `ShowTooltip(t, text, false)` | 翻訳成功、ツールチップ表示 |
| **Translating(target, ac)** | `TranslationFailure(err)` | `Error(err)` | `SameLanguage`なら`HideTooltip`<br>他は`ShowErrorTooltip(target, msg, false)` | 翻訳エラー発生 |
| **Displaying(target, text)**| `MouseLeave` | `Idle` | `HideTooltip` | 表示中のマウスアウト |
| **Displaying(target, text)**| `MouseOverText(newTarget)` | `Hovering(newTarget, dummyTimerId)`| `HideTooltip` + `StartTimer(newTarget)` | 表示中から新しいテキストへホバー |
| **SelectedTranslating(target, ac)**| `TranslationSuccess(t, text)`| `SelectedDisplaying(t, text)`| `ShowTooltip(t, text, true)` | 選択翻訳成功、表示へ |
| **SelectedTranslating(target, ac)**| `TranslationFailure(err)` | `Error(err)` | `SameLanguage`なら`HideTooltip`<br>他は`ShowErrorTooltip(target, msg, true)` | 選択翻訳エラー発生 |
| **SelectedTranslating(target, ac)**| `SelectionCleared` | `Idle` | `CancelTranslation(ac)` + `HideTooltip` | 選択解除時のキャンセル |
| **SelectedTranslating(target, ac)**| ホバー系イベント (MouseOver等) | `SelectedTranslating(target, ac)`| `None` | 選択翻訳中はホバー処理を無視 |
| **SelectedDisplaying(target, text)**| `SelectionCleared` | `Idle` | `HideTooltip` | 選択解除による非表示 |
| **SelectedDisplaying(target, text)**| ホバー系イベント (MouseOver等) | `SelectedDisplaying(target, text)`| `None` | 選択表示中はホバー処理を無視 |
| **Error(err)** | `MouseOverText(newTarget)`| `Hovering(newTarget, dummyTimerId)`| `HideTooltip` + `StartTimer(newTarget)` | エラー表示を消去してホバー開始 |
| **Error(err)** | `MouseLeave` | `Idle` | `HideTooltip` | エラー表示を消去 |
| **Error(err)** | `SelectionCleared` | `Idle` | `HideTooltip` | エラー表示をクリック等で消去 |

---

## 4. 副作用モジュールの設計

### 4.1. `DomUtils.fs` (DOM操作)
*   **テキスト抽出ロジック (`extractTextTarget`)**:
    *   `document.elementFromPoint(clientX, clientY)` を利用し、カーソル位置のDOM要素を取得。
    *   取得した要素の `innerText` に対して、設定に応じたテキスト境界抽出（Sentence または Paragraph）を行う。
    *   **Sentence抽出**: 正規表現 `/[^.!?。！？]+[.!?。！？]*/g` 等を用いてテキストを分割し、カーソル位置の文字が含まれるセンテンスを特定する。
*   **ツールチップ描画 (`renderTooltip` / `removeTooltip`)**:
    *   `id="hover-trans-tooltip"` の `div` を作成または再利用する。
    *   `position: fixed; z-index: 2147483647;` とする。
    *   **ホバー翻訳の場合 (`isSelection` が false)**: マウスの座標 `ClientX`, `ClientY` の右下に配置。見切れる場合は左上に反転。
    *   **選択翻訳の場合 (`isSelection` が true)**: 選択範囲の水平方向の中央かつ下部（`ClientX - tooltipWidth/2`, `rect.bottom + 5`）に中央寄せ配置。ウィンドウ下端をオーバーする場合は、選択範囲の上部（`rect.top - tooltipHeight - 5`）に反転配置する。

### 4.2. `Translation.fs` (翻訳API通信)
*   `fetchTranslation` 関数を提供。シグネチャ: `val fetchTranslation : string -> ExtensionConfig -> obj -> Async<Result<string, TranslationError>>`
*   **翻訳エンジンの処理フロー**:
    1.  `ExtensionConfig.PreferredApi` が `BuiltInAi` の場合、Chrome の実験的機能である Built-in AI Translation API を用いてローカルで翻訳処理を行う。
        *   `window.ai.translator` (もしくは `window.translation`) が利用可能であり、且つ `canTranslate` メソッドで翻訳が可能と判断された場合に翻訳インスタンスを作成して `translate` メソッドを実行する。
        *   Fable による Promise のバインドを介して非同期に結果を取得する。
    2.  Built-in AI API がブラウザに存在しない、もしくは `canTranslate` で利用不可とされた場合、または実行時にエラーが発生した場合は、自動的に `MyMemory` API による `fetch` リクエストにフォールバックする。
    3.  `ExtensionConfig.PreferredApi` が最初から `MyMemory` の場合は、直接 `MyMemory` API を呼び出す。
*   **MyMemory API のリクエスト**:
    *   `ExtensionConfig.MyMemoryEmail` にメールアドレスが設定されている場合、URLに `&de=メールアドレス` を付与し、APIの無料枠を10,000文字/日に拡張してリクエストを送信する。
*   **AbortController のサポート**:
    *   APIリクエストの途中で `abort()` が呼ばれた場合は、非同期処理を安全に中断する。
*   **エラーレスポンス検知とフォーマット修正**:
    *   HTTPステータスコードエラー（例: HTTP 429）が発生した際は、小数点付きの表示を避けるためステータスを整数型にキャストし、`HTTP error: 429` の形式でフォーマットする。
    *   レスポンスが HTTP 200 であっても、返却されるJSON内の `responseStatus` が 200 以外である場合、あるいは `translatedText` に `"QUERY LIMIT EXCEEDED"`, `"MYMEMORY WARNING"` 等のエラーを示す文字列が含まれる場合、通信エラー (`NetworkError`) として扱う。

### 4.3. CSS設計の分離
*   **一般サイトの表示崩れ防止**:
    *   コンテンツスクリプトが読み込むCSSには、一般のウェブサイトのレイアウトを崩す恐れのある汎用セレクタ（`body`, `h1`, `label`, `input`, `select`, `button` 等）を含めない。
    *   ファイル名を他のリソースと競合しにくい `hover-trans-tooltip.css` とし、ツールチップの描画に関するクラス (`.hover-trans-tooltip`, `.hover-trans-tooltip.error`) のみを定義する。
*   **オプション画面専用スタイル**:
    *   オプション画面専用のレイアウトおよびコントロール（`body`, `.settings-container`, `h1`, `button` 等）のスタイルは `public/hover-trans-options.css` に定義する。
    *   `options.html` は `public/hover-trans-options.css` を読み込む。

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

| ソースファイル | テストファイル | 検証方法・アプローチ | 主要なテスト・検証項目 |
| :--- | :--- | :--- | :--- |
| **`src/Domain.fs`**<br>(ドメイン型定義) | [DomainTests.fs](file:///D:/programming/repos/ChromeExtension/HoverTrans/test/DomainTests.fs) | 型安全・疎通検証 | `TargetUnit` などの判別共用体や設定値型定義のコンパイル適合性の確認。 |
| **`src/Logic.fs`**<br>(純粋状態遷移ロジック) | [LogicTests.fs](file:///D:/programming/repos/ChromeExtension/HoverTrans/test/LogicTests.fs) | ユニットテスト (TDD)<br>※目標 90% 以上 | `update` 関数の各状態 (`Idle`, `Hovering`, `Translating`, `Displaying`, `Error`) における全イベント応答と発行コマンド (`Cmd list`) の正確性（全13テスト）。 |
| **`src/DomUtils.fs`**<br>(DOM操作・UI描画) | [DomUtilsTests.fs](file:///D:/programming/repos/ChromeExtension/HoverTrans/test/DomUtilsTests.fs) | 疎通検証 / ブラウザ検証 | `DomUtils` モジュールのコンパイル適合性と、ブラウザ実行時におけるテキスト抽出およびツールチップ描画の動作保証。 |
| **`src/Translation.fs`**<br>(翻訳通信ロジック) | [TranslationTests.fs](file:///D:/programming/repos/ChromeExtension/HoverTrans/test/TranslationTests.fs) | 疎通検証 / API実通信検証 | `fetchTranslation` 非同期通信シグネチャの検証、および MyMemory API による実翻訳・キャンセルの正常性。 |
| **`src/Options.fs`**<br>(設定画面ロジック) | [OptionsTests.fs](file:///D:/programming/repos/ChromeExtension/HoverTrans/test/OptionsTests.fs) | ユニット・UI検証 | 設定のデフォルト値 (`defaultValue`) の保証、および `chrome.storage.sync` を用いた保存UIイベントの疎通。 |
| **`src/ContentScript.fs`**<br>(結合・エントリーポイント) | [ContentScriptTests.fs](file:///D:/programming/repos/ChromeExtension/HoverTrans/test/ContentScriptTests.fs) | 疎通検証 / 実機確認 | イベントディスパッチと副作用処理（`main` ループ）の Fable / JS 環境下における結合適合性。 |
