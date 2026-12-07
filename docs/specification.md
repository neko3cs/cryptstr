# Specification

## Feature list

| Requirement | Command | Detailed behavior |
| --- | --- | --- |
| [FR-01](requirements.md#functional-requirements-and-acceptance-criteria) | `gen` | [Generation rules](#generate-key-material), [key file format](#key-file). |
| [FR-02](requirements.md#functional-requirements-and-acceptance-criteria) | `enc` | [Transformation rules](#encrypt-and-decrypt), [data definitions](#data-definitions). |
| [FR-03](requirements.md#functional-requirements-and-acceptance-criteria) | `dec` | [Transformation rules](#encrypt-and-decrypt), [compatibility](#compatibility). |
| [FR-04](requirements.md#functional-requirements-and-acceptance-criteria) | All commands | [Algorithm selection](#select-an-algorithm), [error reporting](#errors-and-notifications). |

## Business rules

### Select an algorithm

| Input | Expected result |
| --- | --- |
| Algorithm option omitted | Use `AES256`. |
| `AES256`, `TripleDES`, or `DES` | Use the named algorithm for this invocation. |
| Empty or any other name, including a case variant such as `aes256` | Reject the command with a diagnostic that lists the supported names. |

### Generate key material

| Condition | Expected result |
| --- | --- |
| Valid algorithm and writable destination | Generate a key and IV for that algorithm and write them to `cryptstr.json` in the working directory. |
| `cryptstr.json` already exists and can be written | Overwrite its contents with the newly generated pair without prompting. A user who needs the old pair must keep a copy before generating a replacement. |
| Invalid algorithm | Reject the command before writing the file. |
| File write fails | Report a failure. A failure during the write can leave the destination incomplete. |

### Encrypt and decrypt

| Input or condition | Expected result |
| --- | --- |
| `enc` with a valid key and IV | Convert the entire argument to UTF-8 without adding a byte order mark (BOM), encrypt it, and return Base64 ciphertext. An explicit empty argument produces a padded ciphertext block. |
| `dec` with valid ciphertext and matching parameters | Return the decoded plaintext. Decoding defaults to UTF-8, consumes a recognized leading BOM and honors its encoding, and uses replacement characters for invalid text sequences. Consequently a leading U+FEFF in an encrypted UTF-8 string is consumed on recovery. |
| `dec` with an explicit empty ciphertext argument and a valid key and IV | Return an empty result and exit successfully. |
| Malformed Base64 in the key, IV, or ciphertext, or provider-rejected key, IV, block length, or padding | Report failure without writing a transformation result. |
| Incorrect key, IV, algorithm, or altered ciphertext that still passes length and padding checks | A value can be returned. The format cannot authenticate that the result is the original plaintext. |

## Data definitions

Base64 uses the standard alphabet with `=` padding where needed. Input decoding accepts spaces, tabs, carriage returns, and line feeds in the Base64 value. Each operation uses CBC mode with PKCS#7 padding. Ciphertext consists of the encrypted blocks alone. The algorithm name, key, IV, and authentication tag are absent from the ciphertext.

| Algorithm | Generated key (bytes) | Accepted key lengths (bytes) | IV and block size (bytes) |
| --- | ---: | --- | ---: |
| `AES256` | 32 | 16, 24, 32 | 16 |
| `TripleDES` | 24 | 16, 24, subject to provider key validation | 8 |
| `DES` | 8 | 8, subject to provider key validation | 8 |

The `AES256` name identifies the default generation size. Transformation accepts all AES key lengths supported by the provider. The same decoded key, IV, and algorithm must be retained for recovery.

## Inputs, outputs, and integrations

### Command-line interface

| Command form | Required input | Success result |
| --- | --- | --- |
| `cryptstr gen [-a <algorithm>]` | None | Exit code 0, key file written, no standard output. |
| `cryptstr enc <plaintext> -k <key> -v <iv> [-a <algorithm>]` | One plaintext argument, key, and IV | Exit code 0 and Base64 ciphertext on standard output. |
| `cryptstr dec <ciphertext> -k <key> -v <iv> [-a <algorithm>]` | One ciphertext argument, key, and IV | Exit code 0 and plaintext on standard output. |

The long option names are `--key`, `--iv`, and `--algorithms`. The caller uses shell quoting to pass a value containing spaces or shell metacharacters as one argument. The tool adds no line break to transformation output. A newline that belongs to the recovered plaintext remains part of the result. The console and caller control the encoding used to capture standard output.

### Key file

`gen` writes a UTF-8 JSON object without a BOM. The object has two case-sensitive string fields, `Key` and `IV`. Each field contains the standard Base64 encoding of the corresponding bytes. The file contains no algorithm or format version. `enc` and `dec` take the individual field values as arguments. The caller reads and extracts them from the JSON when using a generated file.

### Compatibility

For existing ciphertext, use its original algorithm, key, and IV. For example, recover a legacy TripleDES value with `-a TripleDES` and its original key and IV. The AES256 default applies to each command independently. Ciphertext and key files carry no information that can switch the command to the original algorithm.

## Errors and notifications

| Failure | CLI result and recovery |
| --- | --- |
| Missing required argument or invalid command syntax | The command framework diagnoses the input and returns a nonzero exit code. Correct the command arguments and retry. |
| Unsupported algorithm | The command framework reports the supported names and returns a nonzero exit code. Retry with a listed name and the corresponding parameters. |
| Invalid Base64 or cryptographic failure | The command returns a nonzero exit code and reports the failure. Check the input encoding and the original algorithm, key, and IV. |
| File or working-directory failure | Generation returns a nonzero exit code and reports the failure. Check the working directory and its write permissions before retrying. |

The command framework writes diagnostics to standard output. Callers check the exit code before treating standard output as a transformation result. Diagnostic wording can vary with the command framework and runtime.
