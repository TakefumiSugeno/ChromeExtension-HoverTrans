# タスク管理

本プロジェクト（Chrome拡張機能「ホバー翻訳」）の開発タスク一覧および進行状況です。

## 開発フロー
仕様書駆動開発（SDD）およびテスト駆動開発（TDD）に基づき、以下のステップで進めます。

1. **Step 1: タスク計画と合意**: `doc/tasks/tasks.md` の追加・更新を行い、進め方について合意を得る。
2. **Step 2: 仕様・設計の更新と合意**: `doc/spec.md` および `doc/design_detail.md` の更新を行い、合意を得る。
3. **Step 3: TDD による実装**: テストコードを先行して作成し、実装を進める。
4. **Step 4: ドキュメントの事後同期**: 実装とドキュメントの同期を確認する。

---

## タスク一覧

- [x] **Phase 1: 環境構築と設計合意**
  - [x] 1-1. `doc/tasks/tasks.md` の作成と合意 <!-- id: task-1-1 -->
  - [x] 1-2. `doc/design_detail.md`（詳細設計書）の作成と合意 <!-- id: task-1-2 -->
  - [x] 1-3. プロジェクト初期セットアップ (Fable + Vite + F# .fsproj の構成) <!-- id: task-1-3 -->
  - [x] 1-4. テストプロジェクト (xUnit + FsUnit) のセットアップと疎通確認 <!-- id: task-1-4 -->
- [x] **Phase 2: コアロジックのTDD実装**
  - [x] 2-1. `Domain.fs` (ドメインモデル定義) の作成 <!-- id: task-2-1 -->
  - [x] 2-2. `Logic.fs` の状態遷移 `update` 関数のテストコード作成 (Test First) <!-- id: task-2-2 -->
  - [x] 2-3. `Logic.fs` の `update` 関数の実装 <!-- id: task-2-3 -->
- [x] **Phase 3: 副作用・UI・外部通信の実装**
  - [x] 3-1. `DomUtils.fs` (テキスト抽出、座標計算、ツールチップ描画) の実装 <!-- id: task-3-1 -->
  - [x] 3-2. `Translation.fs` (翻訳APIとの通信・リクエストキャンセル) の実装 <!-- id: task-3-2 -->
  - [x] 3-3. `Options.fs` & `options.html` (設定画面) の実装 <!-- id: task-3-3 -->
  - [x] 3-4. `ContentScript.fs` (イベントリスナーと状態保持の結合) の実装 <!-- id: task-3-4 -->
  - [x] 3-5. `manifest.json`, `styles.css` の作成 <!-- id: task-3-5 -->
- [x] **Phase 4: 動作検証とドキュメント同期**
  - [x] 4-1. Chrome上でのビルド・読み込みと動作確認 <!-- id: task-4-1 -->
  - [x] 4-2. 仕様書・設計書と実装の事後同期確認 <!-- id: task-4-2 -->
- [x] **Phase 5: アイコン作成とドキュメント対比表の追加**
  - [x] 5-1. `doc/tasks/tasks.md` のタスク追加と合意 <!-- id: task-5-1 -->
  - [x] 5-2. アイコン画像のPNG変換と複数解像度設定 <!-- id: task-5-2 -->
  - [x] 5-3. `doc/design_detail.md` への「ソースコードとテストコードの対比表」の追記 <!-- id: task-5-3 -->
  - [x] 5-4. 動作確認と最終ドキュメント同期 <!-- id: task-5-4 -->
- [x] **Phase 6: テストコードとソースコードの1:1構造化**
  - [x] 6-1. `doc/tasks/tasks.md` のタスク追加と合意 <!-- id: task-6-1 -->
  - [x] 6-2. テストプロジェクト内のファイルをソースファイルと1:1に対応する形へリファクタリング (DomainTests.fs, DomUtilsTests.fs, TranslationTests.fs, ContentScriptTests.fs, OptionsTests.fs の新規追加とテストの配置) <!-- id: task-6-2 -->
  - [x] 6-3. `HoverTrans.Tests.fsproj` の更新とビルド・全テスト合格の確認 <!-- id: task-6-3 -->
  - [x] 6-4. `doc/design_detail.md` の対比表の同期と最終コミット <!-- id: task-6-4 -->
- [x] **Phase 7: テキスト選択翻訳機能の追加**
  - [x] 7-1. `doc/tasks/tasks.md` のタスク追加と合意 <!-- id: task-7-1 -->
  - [x] 7-2. `doc/spec.md` および `doc/design_detail.md` の更新と合意（選択翻訳の仕様定義） <!-- id: task-7-2 -->
  - [x] 7-3. `Domain.fs` および `Logic.fs` の更新（選択翻訳イベント・状態モデルの定義） <!-- id: task-7-3 -->
  - [x] 7-4. `LogicTests.fs` への選択翻訳ロジックのテスト追加 (Test First) <!-- id: task-7-4 -->
  - [x] 7-5. `Logic.fs` の `update` 選択翻訳ロジックの実装と全テストパスの確認 <!-- id: task-7-5 -->
  - [x] 7-6. `DomUtils.fs` の更新（選択テキスト取得と座標計算） <!-- id: task-7-6 -->
  - [x] 7-7. `ContentScript.fs` の更新（マウスアップイベント等による監視結合） <!-- id: task-7-7 -->
  - [x] 7-8. 動作検証および最終ドキュメント同期 <!-- id: task-7-8 -->
- [x] **Phase 8: テキスト選択翻訳の安定性改善**
  - [x] 8-1. `doc/tasks/tasks.md` のタスク追加と合意 <!-- id: task-8-1 -->
  - [x] 8-2. `doc/spec.md` および `doc/design_detail.md` の更新と合意 (MouseDownクリア・ディレイ評価・配置最適化設計) <!-- id: task-8-2 -->
  - [x] 8-3. `Logic.fs` & `LogicTests.fs` の更新 (ShowTooltip コマンドに isSelection フラグを追加) <!-- id: task-8-3 -->
  - [x] 8-4. `DomUtils.fs` の更新 (選択範囲中央下寄せ＆見切れ補正の最適化) <!-- id: task-8-4 -->
  - [x] 8-5. `ContentScript.fs` の更新 (mouseup 10ms 遅延および mousedown 時の即時クリア) <!-- id: task-8-5 -->
  - [x] 8-6. ビルド・テスト合格確認と動作検証 <!-- id: task-8-6 -->
- [x] **Phase 9: エラー時ツールチップ表示色変更機能の追加**
  - [x] 9-1. `doc/tasks/tasks.md` のタスク追加と合意 <!-- id: task-9-1 -->
  - [x] 9-2. `doc/spec.md` および `doc/design_detail.md` の更新と合意 (エラー表示コマンド、表示色・スタイル設計) <!-- id: task-9-2 -->
  - [x] 9-3. `Logic.fs` (ShowErrorTooltip の追加と Error 状態の遷移更新) & `LogicTests.fs` のテスト追加・更新 <!-- id: task-9-3 -->
  - [x] 9-4. `public/styles.css` の更新 (エラー表示用 CSS クラスの追加) <!-- id: task-9-4 -->
  - [x] 9-5. `DomUtils.fs` の更新 (エラー状態の描画ハンドリング追加) <!-- id: task-9-5 -->
  - [x] 9-6. `ContentScript.fs` の更新 (ShowErrorTooltip の実行結合) <!-- id: task-9-6 -->
  - [x] 9-7. ビルド・テスト合格確認と動作検証 <!-- id: task-9-7 -->
- [x] **Phase 10: APIエラー検知の判定強化（JSONステータスおよび警告文字列によるエラー判別）**
  - [x] 10-1. `doc/tasks/tasks.md` のタスク追加と合意 <!-- id: task-10-1 -->
  - [x] 10-2. `doc/spec.md` および `doc/design_detail.md` の更新と合意 (エラー検出仕様の追加) <!-- id: task-10-2 -->
  - [x] 10-3. `Translation.fs` の更新 (responseStatus & 警告テキストの判定処理実装) <!-- id: task-10-3 -->
  - [x] 10-4. `TranslationTests.fs` の更新 (警告レスポンス検出のテスト追加) <!-- id: task-10-4 -->
  - [x] 10-5. ビルド・テスト合格確認と動作検証 <!-- id: task-10-5 -->
- [x] **Phase 11: Chromeストア向け README.md の作成**
  - [x] 11-1. `doc/tasks/tasks.md` のタスク追加と合意（現在地） <!-- id: task-11-1 -->
  - [x] 11-2. `README.md` の作成 (機能一覧、使い方、Chromeストア掲載用テキスト案、技術アーキテクチャの解説) <!-- id: task-11-2 -->
  - [x] 11-3. ドキュメントの事後同期とコミット <!-- id: task-11-3 -->

- [x] **Phase 12: キャプチャ画像の作成とREADME.mdへの組み込み**
  - [x] 12-1. `doc/tasks/tasks.md` のタスク追加と合意（現在地） <!-- id: task-12-1 -->
  - [x] 12-2. `generate_image` を用いたホバー翻訳の機能キャプチャ画像（UIイメージ）の生成 <!-- id: task-12-2 -->
  - [x] 12-3. 生成した画像をプロジェクトに保存し、`README.md` に埋め込む <!-- id: task-12-3 -->
  - [x] 12-4. ドキュメントの事後同期とコミット <!-- id: task-12-4 -->

- [x] **Phase 13: コピー/保存ボタンを排除したUIモック画像の再生成と差し替え**
  - [x] 13-1. `doc/tasks/tasks.md` のタスク追加と合意（現在地） <!-- id: task-13-1 -->
  - [x] 13-2. ボタン等の余計なUI要素を排除した、純粋な翻訳テキスト表示のみのツールチップのUI画像の再生成 <!-- id: task-13-2 -->
  - [x] 13-3. 再生成した画像を `doc/capture.png` に上書き保存 <!-- id: task-13-3 -->
  - [x] 13-4. ドキュメントの事後同期とコミット <!-- id: task-13-4 -->

- [x] **Phase 14: ウェブサイト表示崩れの修正 (CSS分割とmanifest.jsonの修正)**
  - [x] 14-1. `doc/tasks/tasks.md` のタスク追加と合意（現在地） <!-- id: task-14-1 -->
  - [x] 14-2. `doc/spec.md` および `doc/design_detail.md` の更新と合意（CSS分割および読み込み設定の修正） <!-- id: task-14-2 -->
  - [x] 14-3. `styles.css` を `hover-trans-tooltip.css` と `hover-trans-options.css` に分割し、汎用的なスタイルが一般のWebサイトに影響しないようにする <!-- id: task-14-3 -->
  - [x] 14-4. `manifest.json` の `css` 指定を `hover-trans-tooltip.css` に更新する <!-- id: task-14-4 -->
  - [x] 14-5. `options.html` のリンクを `hover-trans-options.css` に更新する <!-- id: task-14-5 -->
  - [x] 14-6. ビルドおよび全テストの合格確認、およびChrome上での表示崩れの解消確認 <!-- id: task-14-6 -->
  - [x] 14-7. ドキュメントの事後同期とコミット <!-- id: task-14-7 -->
- [x] **Phase 15: Chrome Built-in AI 翻訳 API の導入と MyMemory フォールバックの実装**
  - [x] 15-1. `doc/tasks/tasks.md` のタスク追加と合意（現在地） <!-- id: task-15-1 -->
  - [x] 15-2. `doc/spec.md` および `doc/design_detail.md` の更新と合意（Chrome Built-in AI の仕様定義とフォールバック設計） <!-- id: task-15-2 -->
  - [x] 15-3. `Domain.fs` の更新（`ExtensionConfig` への `PreferredApi` および `MyMemoryEmail` 追加） <!-- id: task-15-3 -->
  - [x] 15-4. `Options.fs` & `options.html` の更新（優先API選択UIとメールアドレス入力UIの追加）と `OptionsTests.fs` の更新 <!-- id: task-15-4 -->
  - [x] 15-5. `Translation.fs` の更新（Chrome Built-in AI 翻訳 API の呼び出し、MyMemory へのフォールバック、HTTPエラー表示の `%d` 整数化）と `TranslationTests.fs` の更新 <!-- id: task-15-5 -->
  - [x] 15-6. `ContentScript.fs` の更新（設定値の伝搬と翻訳呼び出し結合） <!-- id: task-15-6 -->
  - [x] 15-7. ビルドおよび全テストの合格確認、動作確認 <!-- id: task-15-7 -->
  - [x] 15-8. ドキュメントの事後同期とコミット <!-- id: task-15-8 -->



