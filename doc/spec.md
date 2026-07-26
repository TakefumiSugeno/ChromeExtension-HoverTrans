# Chrome拡張機能「ホバー翻訳」仕様書 (SDD)

## 1. プロジェクト全体像 (Overview)
Webサイト上のテキスト（センテンスまたは段落単位）にマウスカーソルを任意の秒数ホバーした際、その部分の日本語訳をツールチップとして表示するChrome拡張機能（Manifest V3）。
多言語サイトの閲覧時における認知負荷を下げるため、言語判定はすべてAPI側に委ね、ユーザーが意識することなくシームレスに翻訳結果を得られる体験を提供する。

## 2. 言語選定理由 (F# + Fable)
本プロジェクトはブラウザ上で動作するため、最終成果物はJavaScriptである必要がある。設定された絶対優先順位（ClojureCLR > F# > C# > Clojure）に対し、例外規定を適用し **F# + Fable** を採用する。
マウスのホバーイベント、タイマーによる遅延、非同期のAPI通信が交錯するフロントエンド特有の複雑な状態遷移を、F#の判別共用体（Discriminated Unions）を用いて厳密にモデリングすることで、意図しないバグ（例：マウスを外したのに翻訳が表示される等）をコンパイルレベルで防ぐことができるため。

---

## 3. ドメインモデル定義 (Domain Model)
拡張機能のコアとなる状態と設定をF#の型として厳密に定義する。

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
    BoundingRect: float * float * float * float // left, top, width, height
}

// 翻訳処理のエラー状態
type TranslationError =
    | NetworkError of string
    | SameLanguage // APIが日本語と判定し、翻訳が不要（または同一結果）だった場合

// アプリケーションの状態遷移モデル（判別共用体）
type AppState =
    | Idle
    | Hovering of target: TextTarget * timerId: int
    | Translating of target: TextTarget * abortController: obj // APIリクエストのキャンセル用
    | Displaying of target: TextTarget * translatedText: string
    | SelectedTranslating of target: TextTarget * abortController: obj // テキスト選択翻訳用
    | SelectedDisplaying of target: TextTarget * translatedText: string // テキスト選択表示用
    | Error of error: TranslationError
```

## 4. 機能要件 (MoSCoW)

### Must (必須)
*   **イベント監視**: ページ内のテキストノードに対する `mouseover`, `mousemove`, `mouseout` イベントを監視する。
*   **テキスト抽出**: DOMから現在ホバーしている箇所のテキストを、設定された単位（センテンスまたは段落）で抽出する。
*   **タイマー制御**: ホバー開始から `HoverDelayMs` 経過後に翻訳処理を開始する。途中でマウスが外れた場合はタイマーを破棄する。
*   **API通信とキャンセル**: 翻訳APIを非同期で呼び出す。API待機中にマウスが外れた場合は `AbortController` を用いてリクエストをキャンセルする。
*   **ツールチップ描画**: 取得した日本語訳を、カーソル位置の右下に絶対配置（`position: fixed` ＋ `z-index` 最大値）で表示する。画面端で見切れないよう座標を補正する。ツールチップのスタイルは `hover-trans-tooltip.css` に定義し、一般ウェブサイトに悪影響を及ぼす恐れのある汎用セレクタ（`body` や `button` 等）は含めない。コンテンツスクリプトは `hover-trans-tooltip.css` のみを読み込むことで表示崩れを防ぐ。
*   **テキスト選択翻訳**: マウスのドラッグ等でテキストが選択された場合（`mouseup` 時点から 10ms 遅延させて判定）、ホバー翻訳を中断して即座に選択テキストを翻訳する。ドラッグ開始（`mousedown`）時には古い表示を即時にクリアする。選択翻訳時のツールチップは、選択テキストの「中央下部（下部に見切れる場合は上部）」に中央寄せで配置し、選択解除時は非表示に戻す。

### Should (推奨)
*   **オプション画面**: `chrome.storage.sync` を利用し、「待機時間（ミリ秒）」と「抽出単位（Sentence / Paragraph）」を保存・読み込みできるUIを提供する。オプション画面のスタイルは `hover-trans-options.css` に定義し、`options.html` のみがロードする（一般ウェブサイト用のコンテンツスクリプトには読み込ませない）。
*   **センテンス抽出の高度化**: 句点（`.`, `。`, `!`, `?`）を基準としたテキスト境界の判定ロジックの実装（単なる単語取得にならないようにする）。

### Won't (見送り: MVPスコープ外)
*   PDFドキュメント内での動作。
*   Canvas要素や画像内のテキスト抽出（OCR機能）。
*   複数要素を跨ぐ複雑なDOMツリーの完全な文脈維持。

## 5. 推奨技術スタック
*   **コア言語**: F# (Fable 4.x)
*   **ビルドツール**: Vite + vite-plugin-fable
*   **DOM操作**: `Browser.Dom` (Fable標準)
*   **翻訳API**: Chrome Built-in AI Translation API (実験的機能) または 外部APIへの `fetch` (JSON REST)

## 6. API/インターフェース設計 (純粋関数と副作用の分離)

```fsharp
module Interface

open Domain

// 純粋関数: 現在の状態と発生したイベント、設定を受け取り、新しい状態を返す
val update : AppState -> Event -> ExtensionConfig -> AppState

// 副作用: DOMからテキスト抽出（正規表現によるSentence境界判定を含む）
val extractTextTarget : Browser.Types.MouseEvent -> TargetUnit -> TextTarget option

// 副作用: 翻訳APIの呼び出し（Promise/Async）
val fetchTranslation : string -> ExtensionConfig -> obj -> Async<Result<string, TranslationError>>

// 副作用: DOMへの描画・破棄
val renderTooltip : TextTarget -> string -> unit
val removeTooltip : unit -> unit
```

## 7. 補完仕様（エッジケースのハンドリング）
*   **状態の競合排除**: `update` 関数において、`mouseout` イベントを受け取った際は、現在の状態が `Hovering` であれば `clearTimeout` を、`Translating` であれば `abortController.abort()` を直ちに発火させ、必ず `Idle` 状態へ遷移させる。
*   **ツールチップの座標補正**: ツールチップの右端または下端が `window.innerWidth` / `innerHeight` を超える場合、カーソルの「左上」側に表示位置を反転させるロジックを `renderTooltip` に内包する。
*   **言語判定の挙動**: APIリクエストの戻り値が原文と同一（＝すでに日本語である、もしくは翻訳対象外）の場合、状態を `Error(SameLanguage)` とし、ツールチップは表示しない（サイレントに終了する）。
*   **APIエラー表示の挙動**: API呼び出し制限（`QUERY LIMIT ~`等）や通信エラーが発生した場合、ツールチップの背景色および境界線を警告用の赤色系に変更し、エラーテキストを表示してユーザーに通知する。なお、APIがHTTP 200を返しつつJSONの `responseStatus` フィールドにエラーコードを入れる場合、および `translatedText` に制限超過メッセージ（例: `"QUERY LIMIT EXCEEDED"`, `"MYMEMORY WARNING"`) を入れる場合もエラーとして検出し、赤色警告表示を行う。このエラー表示はマウスアウトまたはクリックによって即座に消去される。
*   **翻訳APIの動作とフォールバック**:
    *   設定された `PreferredApi` が `BuiltInAi` である場合、Chrome の実験的機能である Chrome Built-in AI Translation API (`window.ai.translator` または `window.translation`) を用いてローカルで翻訳処理を行う。
    *   実行環境が Built-in AI に未対応である場合、またはモデルのロードに失敗した場合は、自動的に `MyMemory` API 呼び出しへフォールバックする。
*   **HTTPエラー表記の整数化**:
    *   APIから通信エラー（HTTP 429など）が返された場合、ツールチップへのエラー表示は小数点付き（例: `HTTP error: 429.0000`）ではなく、整数表記（例: `HTTP error: 429`）で表示する。
*   **MyMemory APIの無料枠拡大**:
    *   設定された `MyMemoryEmail` が空でない場合、MyMemory APIリクエストのURL末尾に `&de=メールアドレス` を付与してリクエストを送信する（これにより1日の無料枠が1,000文字から10,000文字へ拡張される）。


## 8. フォルダ構成
```text
/
├── src/
│   ├── Domain.fs         # 型定義・判別共用体
│   ├── Logic.fs          # 純粋な状態遷移ロジック (update関数)
│   ├── DomUtils.fs       # テキスト抽出・座標計算・ツールチップ描画
│   ├── Translation.fs    # 翻訳APIとの通信ロジック
│   ├── ContentScript.fs  # DOM監視・イベントリスナー登録 (エントリーポイント)
│   └── Options.fs        # オプション画面のロジック
├── public/
│   ├── manifest.json     # Manifest V3 定義
│   ├── options.html      # オプション画面UI
│   ├── hover-trans-tooltip.css # ツールチップ用スタイル (コンテンツスクリプト用)
│   └── hover-trans-options.css # オプション画面用スタイル (オプション画面専用)
├── fsharp-chrome-ext.fsproj
├── package.json
└── vite.config.js
```

## 9. AIプロンプト用要約 (実装指示用)

あなたは熟練のF#およびChrome拡張機能エンジニアです。
ViteとFableを使用して、Webサイトのテキストをホバー翻訳するChrome拡張機能（Manifest V3）を実装してください。

【アーキテクチャ・制約要件】
1. ドメインモデルとして `AppState` (Idle | Hovering | Translating | Displaying | Error) を定義し、状態遷移を厳密に管理してください。
2. マウスが要素から外れたら直ちに `Idle` に戻り、実行中のタイマー（`Hovering`時）やAPIリクエスト（`Translating`時、AbortControllerを使用）をキャンセルしてください。
3. 抽出対象は「センテンス（句読点で分割）」または「段落」とし、オプション画面（`chrome.storage.sync`）から設定値（待機秒数・抽出単位）を読み込んで動作させてください。
4. 翻訳APIは外部から注入可能なインターフェースとし、モックとして単純な `fetch` 関数を用意してください。
5. 出力はまず `fsharp-chrome-ext.fsproj` と `Domain.fs`、次に純粋なロジックを担う `Logic.fs` を提示し、確認を求めてください。