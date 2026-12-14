# SC-002: 過去アルゴリズムで暗号化した文字列を復元する

## ステータス（Status）

Active

## 概要

利用者が既定値（`AES256`）以外の対応アルゴリズム（`TripleDES` または `DES`）を明示指定して鍵生成・暗号化・復号を行い、過去の暗号文を復元する業務シナリオ。元のアルゴリズム・鍵・IV・暗号文を保持している状態を開始条件とし、元の平文が復元されること、および不正な入力や未対応アルゴリズムが失敗として検出されることを完了時の状態とする。

## 業務フロー

```mermaid
flowchart TD
    Start([開始: 対象アルゴリズムを選択]) --> Specify[TripleDES または DES を -a で明示指定]
    Specify --> Gen[cryptstr gen -a <alg> で鍵ファイルを生成]
    Gen --> Enc[cryptstr enc -a <alg> で暗号文を作成]
    Enc --> DecCheck{正しい鍵・IV・暗号文か}
    DecCheck -->|はい| Dec[cryptstr dec -a <alg> で元の平文を復元]
    DecCheck -->|いいえ| Err[0 以外の終了コードと診断を出力して失敗]
    Dec --> End([完了: 元の平文を取得])
    Err --> EndErr([異常終了: 変換結果は出力しない])
```

## 手順

1. 利用者は対象アルゴリズム（`TripleDES` または `DES`）を `-a` で明示指定して `cryptstr gen -a <alg>` を実行し、鍵ファイルを取得する。
2. 利用者は同じアルゴリズムと鍵・IV を指定して `cryptstr enc <平文> -k <Key> -v <IV> -a <alg>` を実行し、暗号文を取得する。
3. 利用者は取得した暗号文と元のアルゴリズム・鍵・IV を指定して `cryptstr dec <暗号文> -k <Key> -v <IV> -a <alg>` を実行し、元の平文を復元する。
   - 3a. 必須オプション（`-k` や `-v`）が不足している場合は、0 以外の終了コードで失敗する。
   - 3b. 鍵・IV・暗号文が不正な Base64 またはアルゴリズムの要件を満たさない場合は、0 以外の終了コードで失敗し、変換結果を出力しない。

## 合格条件（Given-When-Then）

```gherkin
Scenario: TripleDES および DES を明示指定して暗号化・復号を往復する
  Given 書き込み可能な作業ディレクトリがある
  When "cryptstr gen -a TripleDES" を実行し、得られた Key と IV で "cryptstr enc \"legacy-secret\" -k <Key> -v <IV> -a TripleDES" を実行する
  Then 終了コード 0 で Base64 暗号文が出力される
  When その暗号文に対して "cryptstr dec <暗号文> -k <Key> -v <IV> -a TripleDES" を実行する
  Then 終了コード 0 で元の平文 "legacy-secret" が末尾改行なしで出力される

Scenario: 必須オプション不足または不正な Base64 入力で失敗する
  Given 任意の作業ディレクトリがある
  When "cryptstr enc \"hello\"" または "cryptstr dec \"!!!\" -k \"!!!\" -v \"!!!\" -a DES" を実行する
  Then 0 以外の終了コードで失敗し、診断メッセージが出力される
```

## 関連する機能要件・受け入れ基準

- [requirements.md 機能要件と受け入れ基準](../requirements.md#機能要件と受け入れ基準): FR-01、FR-02、FR-03、FR-04
- [requirements.md 非機能要件](../requirements.md#非機能要件): NFR-01、NFR-02
