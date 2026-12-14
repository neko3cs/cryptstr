# アーキテクチャ設計書

## 技術決定（ADR）の定義

| 番号 | タイトル | ステータス | 決定の要約 |
| :--- | :--- | :--- | :--- |
| ADR-001 | [鍵ファイルにバージョンやアルゴリズム情報を含めない](adr/ADR-001-flat-key-file-without-metadata.md) | Accepted | `cryptstr.json` を `Key` と `IV` の2項目のみのフラットな JSON とし、既存スクリプトとの後方互換性を維持する。 |
| ADR-002 | [ConsoleAppFramework の採用と標準出力への診断出力](adr/ADR-002-consoleappframework-and-stdout-diagnostics.md) | Accepted | CLI 引数解析・バリデーションに ConsoleAppFramework を採用し、診断出力先（標準出力）と終了コード制御をフレームワークの標準挙動に委ねる。 |
| ADR-003 | [アルゴリズム定義の単一レジストリ集約](adr/ADR-003-centralized-algorithm-registry.md) | Accepted | 対応アルゴリズム名の定義・バリデーション・鍵生成・暗号プロバイダー生成を単一の `AlgorithmRegistry` に集約する。 |

## アーキテクチャスタイル・分割方針定義

CryptStr は .NET 10 の単一プロセスとしてローカルで動作するレイヤード CLI アーキテクチャを採用する。外部ネットワークやデータベースを持たず、コマンド層の入出力と暗号処理層を明確に分離し、依存方向を **CLI 層 → アルゴリズム管理層 → 暗号処理層 → .NET ランタイム** の一方向に固定する。

```mermaid
flowchart LR
    User[利用者 / 呼び出し元スクリプト] -->|CLI 引数| CLI[CLI 層]
    CLI -->|アルゴリズム名・入力| Registry[アルゴリズム管理層]
    Registry -->|生成・解決| Crypto[暗号処理層]
    Crypto -->|暗号 API 呼び出し| Runtime[.NET System.Security.Cryptography]
    CLI -->|変換結果 / 診断| Stdout[標準出力]
    CLI -->|gen のみ| KeyFile[ローカル cryptstr.json]
```

| 制約 | 強制・確認手段 |
| :--- | :--- |
| ターゲットフレームワーク（`net10.0`）およびパッケージ依存関係の整合 | ビルド（`make build` / `src/CryptStr.slnx`）で構造的に強制する。 |
| 暗号処理層が CLI フレームワーク・標準出力・ファイルシステム（作業ディレクトリ）に依存しないこと | PR レビューで `architecture.md` と照合する。 |
| 標準出力および `cryptstr.json` への入出力が CLI 層に集約されていること | PR レビューで `architecture.md` と照合する。 |
| アルゴリズム名の受け入れ判定と処理振り分けが単一のレジストリを正本としていること | PR レビューおよび単体テストで照合する。 |

ソフトウェア固有のコンポーネント分割と各責務の詳細は [仕様書のコンポーネント・モジュール構成定義](specification.md#コンポーネントモジュール構成定義) を参照する。

## 技術スタック定義

| 区分 | 技術・製品 | バージョン / 制約 | 役割・選定理由 |
| :--- | :--- | :--- | :--- |
| 言語・ランタイム | C# / .NET | `net10.0`（SDK は `global.json` で `10.0.100` 以上の最新安定版） | .NET ツール（`PackAsTool=true`）としてクロスプラットフォームに配布・実行するため。 |
| CLI フレームワーク | ConsoleAppFramework | `5.7.13`（Source Generator 利用・`PrivateAssets=all`） | 引数解析・DataAnnotations バリデーション・ヘルプ生成を低オーバーヘッドで実装するため（[ADR-002](adr/ADR-002-consoleappframework-and-stdout-diagnostics.md)）。 |
| 暗号処理 | .NET `System.Security.Cryptography` | .NET 10 標準ライブラリ | `Aes` / `TripleDES` / `DES` の共通鍵暗号と鍵・IV 生成をプラットフォームの暗号プロバイダーへ委ねるため。 |
| JSON シリアライズ | .NET `System.Text.Json` | .NET 10 標準ライブラリ | 追加依存なしで `cryptstr.json` を UTF-8（BOM なし）出力するため。 |
| テスト・アサーション | xUnit / Shouldly / coverlet.collector | `xunit 2.5.3` / `Shouldly 4.3.0` / `coverlet.collector 6.0.0` | 単体テスト・モジュール間結合テスト・別プロセスシステムテストおよび Cobertura カバレッジ収集のため。 |
| ビルド・自動化 | GNU Make / GitHub Actions | `Makefile` / `ubuntu-latest` | ローカル開発・AI エージェント・CI で同一の検証コマンド（`make` ターゲット）を実行するため。 |

## 通信・データ・連携方式定義

| 領域 | 採用方式 | 方針・制約 |
| :--- | :--- | :--- |
| 外部通信・外部連携 | なし（完全ローカル完結） | コマンド実行時にネットワーク通信・外部 API・DB 接続を行わない。初回インストール・パッケージ復元・依存脆弱性監査のみ NuGet ソースへ接続する。 |
| ローカルファイル永続化 | 固定パス（`<作業ディレクトリ>/cryptstr.json`）への直接上書き（`File.WriteAllText`） | 一時ファイル置換・バックアップ・専用排他制御・復旧ジャーナルは設けない。書き込み中断時は利用者が点検・再生成する（[ADR-001](adr/ADR-001-flat-key-file-without-metadata.md)）。 |
| 標準入出力・終了コード | 変換結果および診断を標準出力へ書き出し、終了コード（0 / 非 0）で成否を通知 | 変換結果は処理が正常完了してから末尾改行なしで書き出す（[ADR-002](adr/ADR-002-consoleappframework-and-stdout-diagnostics.md)）。 |

## 運用・開発基盤定義

| 領域 | 構成・ツール / 方式 | 目的・制約・限界 |
| :--- | :--- | :--- |
| 開発・検証タスク実行 | [Makefile](../Makefile) | `restore` / `build` / `test` / `coverage` / `format-check` / `pack` / `check` およびセキュリティ監査・カバレッジ閾値検証の正本とする。Coverlet の計測と `test` / `pack` の競合を防ぐため `.NOTPARALLEL` を維持する。 |
| SDK バージョン固定 | [global.json](../global.json) | `10.0.100`（`rollForward: latestFeature`、`allowPrerelease: false`）で開発端末と CI の SDK 系統を揃える。 |
| PR / push 向け CI | GitHub Actions（`ubuntu-latest`） | PR およびメインブランチ更新時にフォーマット検査・Release ビルド・テスト（単体・モジュール間結合・別プロセスシステムテスト）・カバレッジ 100% 検証・NuGet 脆弱性監査・パッケージ作成を自動実行する。 |
| リリース・パッケージ配布 | [.github/workflows/release.yml](../.github/workflows/release.yml) | GitHub Release 公開時にタグと `CryptStr.csproj` の `<Version>` 一致を検証し、品質チェック通過後に OIDC（Trusted Publishing）で NuGet.org へ `.nupkg` を公開する。 |
| NFR-01（ローカル処理）の実現 | ランタイム標準の暗号プロバイダーとローカルファイルのみ使用 | インストール済みツールの実行にネットワークや認証情報は不要。パッケージ復元・初回インストール時のみ NuGet ソース接続が必要。 |
| NFR-02（スクリプト利用と配布）の実現 | `PackAsTool=true`・`ToolCommandName=cryptstr`・末尾改行なしの標準出力 | 呼び出し元はステータス文言や余分な改行を除去せず変換結果を取得できる。ただし診断出力も標準出力に書かれるため、終了コードの確認が必須。 |
| NFR-03（データの保存範囲）の実現 | 変換処理のインメモリ実行（`MemoryStream`）と `gen` 時のみのファイル出力 | 鍵ファイルは平文 JSON としてファイルシステムのアクセス権に従い保存される。コマンド引数はプロセス一覧やシェル履歴から参照されうる。また CBC 暗号文には認証タグがなく、完全性・送信元検証は行えない。 |

## コーディングルール定義

### アルゴリズム名の単一管理と大文字・小文字の区別

- **内容**: 対応アルゴリズム名は大文字・小文字を区別（`StringComparer.Ordinal`）し、入力バリデーション・鍵生成・暗号プロバイダー解決のすべてで `AlgorithmRegistry` を経由する。
- **採用理由**: バリデーションと実行時ディスパッチの定義元が分離すると、アルゴリズム追加・廃止時に不整合が生じるため（[ADR-003](adr/ADR-003-centralized-algorithm-registry.md)）。

### プラットフォーム暗号プロバイダー利用と暗号形式互換の維持

- **内容**: 鍵・IV 生成と暗号化・復号には .NET 標準の `System.Security.Cryptography` を使用する。プロバイダーや依存ライブラリを変更する場合は、[仕様書の内部のデータ構造と型](specification.md#内部のデータ構造と型) に定めたバイト表現・CBC モード・PKCS#7 パディング・デコード規則を維持する。
- **採用理由**: 独自の暗号実装による脆弱性混入を避けつつ、過去のリリースで生成した暗号文の復号互換性を守るため。

### 変換結果の遅延出力と例外伝播

- **内容**: `enc` / `dec` の変換結果は暗号処理が正常完了してから `Console.Write` で出力する。引数・暗号処理・ファイル操作の失敗は握りつぶさず、ConsoleAppFramework のエラー処理機構へ伝播させる。
- **採用理由**: 失敗時に途中結果が標準出力へ混入するのを防ぎ、終了コードによる成否判定を確実にするため。
