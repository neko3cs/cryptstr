# cryptstr

Crypting string tool.

Download here 👉 [CryptStr - nuget.org](https://www.nuget.org/packages/CryptStr/)

## How to use

### Generate Key File

First, you have to generate config file.

```
$ cryptstr gen
$ cryptstr gen -a <algorithms>
```

Then, config file (named ```cryptstr.json```) has generated.

Config file contents like that.👇

```
{"Key":"<Base64String>","IV":"<Base64String>"}
```

I recommend you might register to environment variable.

That would be easier to use this command.

### Supported Algorithms

- `AES256` (default)
- `TripleDES`
- `DES`

### Encrypt String Value

```
$ cryptstr enc <plain_string_value> -k <key_of_config_file> -v <iv_of_config_file>
$ cryptstr enc <plain_string_value> -k <key_of_config_file> -v <iv_of_config_file> -a <algorithms>
```

### Decrypt String Value

```
$ cryptstr dec <encrypted_string_value> -k <key_of_config_file> -v <iv_of_config_file>
$ cryptstr dec <encrypted_string_value> -k <key_of_config_file> -v <iv_of_config_file> -a <algorithms>
```

## 開発コマンド

GNU Make と .NET 10 SDK を用意し、リポジトリのルートで実行します。`global.json` により、インストール済みの安定版 .NET 10 SDK のうち最新のものが選ばれます。AI エージェントや CI からも、目的に対応する同じターゲットを使えます。

| コマンド | 実行内容 |
| --- | --- |
| `make` | 利用できるターゲットを表示 |
| `make restore` | ソリューションの NuGet 依存関係を復元 |
| `make build` | 依存関係を復元し、ソリューションを Release 構成でビルド |
| `make test` | Release ビルド後に全 xUnit テスト（単体・モジュール間結合・別プロセス CLI システムテスト）を実行 |
| `make coverage` | 単体・モジュール間結合テストを実行し、Cobertura レポートを `artifacts/coverage/` 以下に出力して行・分岐カバレッジ 100% を検証 |
| `make format-check` | ソースコードのフォーマットを検査 |
| `make security-audit` | 直接・推移 NuGet 依存関係の脆弱性監査を実行（High / Critical 検出時は失敗） |
| `make quality-gate` | フォーマット検査、ビルド、テスト、カバレッジ検証、脆弱性監査を順番に実行 |
| `make pack` | Release ビルド後に .NET ツールの `.nupkg` を `artifacts/packages/` に出力 |
| `make check` | 品質ゲート（`make quality-gate`）とパッケージ作成（`make pack`）をまとめて実行 |
