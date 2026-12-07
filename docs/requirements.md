# Requirements

## Purpose and background

CryptStr lets a user encrypt a short string locally, carry the encrypted value as text, and recover the original string using the same cryptographic parameters. It also creates the key material needed for a new encryption workflow.

## Intended users

Developers and command-line users who need a reversible text transformation in a terminal or script. Users recovering previously encrypted values also need to select the original algorithm explicitly when it differs from the default.

## Usage scenarios and system scope

The tool provides three local operations: generate key material, encrypt one string, and decrypt one encrypted value. Its interfaces are command-line arguments, standard output, and the key file written during generation. Users manage the key file and any encrypted values they choose to keep.

## Business requirements

1. The user chooses the algorithm and generates a new key and initialization vector (IV), or retrieves the values for an existing encrypted string. The tool writes newly generated values to a local key file.
2. For encryption, the user supplies the string and key material. The tool returns a text value that the user can capture or transfer.
3. For recovery, the user supplies that value and its original algorithm, key, and IV. The tool returns the decrypted text. The user retains the association between the encrypted value and those parameters for as long as recovery is needed.

## Functional requirements and acceptance criteria

| ID | Requirement | Acceptance criteria |
| --- | --- | --- |
| FR-01 | Generate key material | The generation command writes a key file in the working directory. The key and IV can be used with the selected algorithm. |
| FR-02 | Encrypt a string | With valid inputs, the encryption command returns a Base64 value on standard output with no added line break. The user can capture that value directly in a script. |
| FR-03 | Recover an encrypted string | With matching parameters, the decryption command returns the original text within the encoding boundaries defined in the specification. An eligible legacy value can be recovered by selecting its original algorithm. |
| FR-04 | Select an algorithm and detect invalid input | All three operations use AES256 when the algorithm is omitted. Users can select a supported algorithm explicitly. Unsupported names, missing required arguments, and input rejected by the cryptographic provider produce a command failure. |

See [the specification](specification.md#feature-list) for the corresponding behavior and data formats.

## Non-functional requirements

| ID | Requirement | Acceptance criteria |
| --- | --- | --- |
| NFR-01 | Local processing | The installed tool completes all three operations without a network connection or service credentials. |
| NFR-02 | Scripting and distribution | CryptStr is installable as a .NET tool for .NET 10. A caller can capture successful transformation output without stripping status text or an added line break. |
| NFR-03 | Storage boundaries | The tool writes key material only through the generation command. Encryption and decryption keep intermediate data in memory. Users control access to the key file and the environment in which they supply command arguments. |

## Out of scope

- File or batch encryption, a graphical interface, and remote processing. The tool accepts one text value per transformation.
- Key custody, backup, recovery, and automatic migration. These require the user to retain and identify the original algorithm, key, and IV.
- Authenticated encryption or verification of message origin. The existing format does not carry an authentication tag.

## Glossary

| Term | Meaning |
| --- | --- |
| Plaintext | The string supplied to encryption or recovered through decryption. |
| Ciphertext | The encrypted bytes, conveyed by CryptStr as a Base64 string. |
| Key | The secret value shared by encryption and decryption. |
| Initialization vector (IV) | The value used with the key to start the transformation. The same IV is required for recovery. |
| Key file | The local `cryptstr.json` file containing one generated key and IV pair. |
