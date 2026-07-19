# AGENTS

## 構成

- `doc/`
  - 仕様書などのドキュメントのルートディレクトリ
- `doc/spec.md`
  - [システム仕様書](file:///D:/programming/repos/TagBasedVideoManager/doc/spec.md)
- `doc/design_detail.md`
  - 詳細設計書（後ほど作成予定）
- `doc/tasks/`
  - タスク管理ドキュメントの配置ディレクトリ
- `doc/tasks/tasks.md`
  - [タスク管理ファイル](file:///D:/programming/repos/TagBasedVideoManager/doc/tasks/tasks.md)
- `doc/work/`
  - 開発に必要なテンポラリのディレクトリ
- `src/`
  - ソースコードのルートディレクトリ
- `test/`
  - テストコードのルートディレクトリ（xUnit + FsUnit プロジェクト）

## 利用可能なMCPサーバ

## 利用可能なSkills

## 運用ルール

### 基本原則: 仕様書駆動開発（Specification-Driven Development）

> **原則**: ドキュメントを更新しユーザと合意してから実装に移行する。合意なしに実装を開始してはならない。

開発は必ず以下のフローで進める:

#### Step 1: タスク計画と合意
1. ユーザの指示に対して、`doc/tasks/tasks.md` にタスクを追加・更新し、**進め方をユーザに提示して合意を得る**。
2. 合意後、`doc/tasks/tasks.md` を commit する (ブランチ: `alpha`)。

#### Step 2: 仕様・設計の更新と合意
1. `doc/spec.md`（システム仕様書）および `doc/design_detail.md`（詳細設計書）を更新する。
2. 変更内容をユーザに提示し、**仕様・設計の合意を得る**。
3. 合意後、ドキュメントを commit する (ブランチ: `alpha`)。

#### Step 3: TDD による実装
1. `doc/tasks/tasks.md`、`doc/spec.md`、`doc/design_detail.md` の内容に基づき実装する。
2. **テストコードを実装コードより先行して作成する（Test First）**。
3. テストがグリーンになるまで実装を繰り返す。
4. ソースコード・テストコードを commit する (ブランチ: `alpha`)。

#### Step 4: ドキュメントの事後同期
1. 実装で仕様・設計から変更が生じた場合は、`doc/spec.md`、`doc/design_detail.md` に反映する。
2. ドキュメントを commit する (ブランチ: `alpha`)。
3. **commit 直後、1つ前の履歴と比較して既存情報の欠落がないか確認し、欠落があれば復元すること**。
