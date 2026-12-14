# SC-001: 新規鍵生成から文字列の暗号化・復号まで行う

## ステータス（Status）

Active

## 概要

利用者が既定アルゴリズム（`AES256`）で鍵ファイル（`cryptstr.json`）を生成し、その鍵と IV を用いて文字列を暗号化・復号する一連の業務シナリオ。任意の書き込み可能な作業ディレクトリを開始条件とし、元の平文が末尾改行なしで復元されることを完了時の状態とする。

## 業務フロー

```mermaid
flowchart TD
    Start([開始: 作業ディレクトリを用意]) --> Gen[cryptstr gen を実行]
    Gen --> CheckExist{cryptstr.json が既存か}
    CheckExist -->|はい| Overwrite[確認なしで新しい鍵・IV で上書き]
    CheckExist -->|いいえ| Create[cryptstr.json を新規作成]
    Overwrite --> ReadKey[利用者が Key と IV を取り出す]
    Create --> ReadKey
    ReadKey --> Enc[cryptstr enc で平文を暗号化]
    Enc --> Cipher[標準出力から末尾改行なしで暗号文を取得]
    Cipher --> Dec[cryptstr dec で暗号文を復号]
    Dec --> End([完了: 元の平文を末尾改行なしで取得])
```

## 手順

1. 利用者は書き込み可能な作業ディレクトリで `cryptstr gen` を実行する。
   - 1a. 作業ディレクトリに `cryptstr.json` が既に存在する場合は、確認なしで新しい鍵と IV が上書きされる。
   - 1b. 未対応のアルゴリズム（例: `-a aes256`）を指定した場合は失敗し、鍵ファイルは作成・変更されない。
2. 利用者は生成された `cryptstr.json` から `Key` と `IV` の値を取り出す。
3. 利用者は `cryptstr enc <平文> -k <Key> -v <IV>` を実行し、終了コード 0 と標準出力の Base64 暗号文（末尾改行なし）を取得する。
4. 利用者は `cryptstr dec <暗号文> -k <Key> -v <IV>` を実行し、終了コード 0 と標準出力の平文（末尾改行なし）を取得する。

## 合格条件（Given-When-Then）

```gherkin
Scenario: 既定アルゴリズムで鍵生成・暗号化・復号を往復する
  Given 書き込み可能な空の作業ディレクトリがある
  When "cryptstr gen" を実行する
  Then 終了コード 0 で完了し、標準出力は空であり、作業ディレクトリに Key と IV を持つ cryptstr.json が作成される
  When cryptstr.json の Key と IV を使って "cryptstr enc \"こんにちは、CryptStr!\" -k <Key> -v <IV>" を実行する
  Then 終了コード 0 で完了し、標準出力に末尾改行なしの Base64 暗号文が出力される
  When その暗号文と同一の Key・IV で "cryptstr dec <暗号文> -k <Key> -v <IV>" を実行する
  Then 終了コード 0 で完了し、標準出力に元の平文 "こんにちは、CryptStr!" が末尾改行なしで出力される

Scenario: 既存の cryptstr.json がある状態で鍵を再生成する
  Given 作業ディレクトリに既存の cryptstr.json が存在する
  When "cryptstr gen" を実行する
  Then 終了コード 0 で完了し、cryptstr.json が確認なしで新しい有効な Key と IV に上書きされる

Scenario: 未対応アルゴリズムで鍵生成を試みる
  Given 書き込み可能な空の作業ディレクトリがある
  When "cryptstr gen -a aes256" を実行する
  Then 0 以外の終了コードで失敗し、対応アルゴリズム一覧が診断出力され、cryptstr.json は作成されない
```

## 関連する機能要件・受け入れ基準

- [requirements.md 機能要件と受け入れ基準](../requirements.md#機能要件と受け入れ基準): FR-01、FR-02、FR-03、FR-04
- [requirements.md 非機能要件](../requirements.md#非機能要件): NFR-01、NFR-02、NFR-03
