# Architecture

## System structure and boundaries

CryptStr runs as a single local .NET 10 tool process. Data enters through command arguments. The terminal or calling process receives the transformation result. Generation writes to the working directory. Runtime commands have no network or database dependency.

```mermaid
flowchart LR
    User[User or calling script] -->|Command arguments| CLI[CryptStr CLI]
    CLI -->|Algorithm selection| Crypto[Cryptographic transformations]
    Crypto -->|Provider operations| Runtime[.NET cryptography]
    CLI -->|Encryption or decryption result| Output[Standard output]
    CLI -->|Generation only| File[Local cryptstr.json]
```

## Responsibilities and dependency direction

| Boundary | Responsibility and dependency |
| --- | --- |
| Command interface | ConsoleAppFramework binds arguments and reports command errors. The command boundary owns standard output and key-file writes. |
| Algorithm selection | One registry defines the supported names and pairs each name with key generation and transformation. Validation and dispatch both depend on that registry so they agree on which names are accepted. |
| Cryptographic transformations | The shared transformation logic handles Base64 and text conversion. Algorithm providers supply symmetric primitives and generate key material through `System.Security.Cryptography`. This layer is independent of command parsing, the working directory, and the console. |

The build checks the package target and compiled dependencies. Review changes to ensure the command boundary owns input and output, the registry remains the single source of supported names, and cryptographic providers remain independent of the CLI and filesystem.

## Persistence, consistency, and migration

The only tool-managed file is `cryptstr.json`. Generation writes the complete JSON document to a fixed path with a direct overwrite. The write uses no temporary replacement file, backup, file lock protocol, or recovery journal. After an interrupted write, the user must inspect the file or regenerate it and use the retained original parameters to recover old ciphertext.

The artifact has no schema version or algorithm metadata. Keeping its two fields stable preserves compatibility with scripts that extract them. Existing ciphertext stays in its original format. The caller selects the original algorithm during recovery, including when restoring data produced under a different default.

## Shared implementation conventions

- Keep algorithm names case-sensitive and use the registry for both generation and transformations.
- Use the platform cryptographic providers for generating key material and performing transformations. Preserve the byte representation, mode, padding, and decoding rules in the [specification](specification.md#data-definitions) when changing providers or dependencies.
- Emit the successful transformation value only after the operation completes. Let argument, cryptographic, and file errors propagate to the command framework for reporting.

## How non-functional requirements are met

- **NFR-01** is met by the local process boundary, the runtime cryptography providers, and local file access. Initial tool installation and package restore can require access to a package source.
- **NFR-02** is met by packaging the executable as the `CryptStr` .NET tool with the `cryptstr` command, and by using standard output for the result without a terminator.
- **NFR-03** is met by memory-backed transformations and a dedicated generation command that writes the key file. The file contains readable key material and inherits the applicable filesystem permissions. Command arguments can be visible in process inspection and shell history. CBC ciphertext has no authentication tag, so decryption success alone does not establish integrity or origin.
