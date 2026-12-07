# Test plan

## Test scope

Verify local key-file generation, command input handling, encryption and recovery, compatibility with original algorithm selections, and command failure reporting. Verify packaging and the ability to run the installed tool without network access. Use the [requirements](requirements.md) and [specification](specification.md) as the acceptance criteria and expected behavior.

## Test levels and tools

| Design under verification | Verification and tools |
| --- | --- |
| [Business requirements](requirements.md#business-requirements) | Run the installed CLI as separate processes from PowerShell to exercise the key-generation, encryption, and recovery workflow. For acceptance, a reviewer also verifies that a user can identify and retain the parameters required to recover an existing value. The reviewer makes the release decision. |
| [Non-functional requirements](requirements.md#non-functional-requirements) | Verify local execution by running the installed tool with networking disabled. Verify distribution by packing and installing from a local NuGet source. Observe process exit codes, output boundaries, and filesystem effects in an isolated working directory. |
| [Specification](specification.md) | Use xUnit and Shouldly for single-feature integration checks with real cryptographic providers, JSON, and temporary files. Process-level checks cover argument binding, exit codes, and output streams wherever calling a handler directly cannot verify the CLI contract. |
| [Architecture](architecture.md) | Use the build to verify the runtime target and declared dependencies, and review filesystem and stdout ownership, algorithm registration, and provider independence against the architecture. |
| Detailed design | Use xUnit and Shouldly for focused checks of provider selection, validation, and transformation behavior. Review assertions against the documented outcomes and the failure modes they are intended to detect. |

## Test environment and external boundaries

- Use the .NET 10 runtime and an SDK that supports building `net10.0`. Run the same Release checks from [the solution](../src/CryptStr.slnx) on a developer workstation and in CI when a runner is configured.
- Use disposable directories, generated test keys, and synthetic text. Exercise real filesystem writes and runtime cryptography. In-process tests that redirect the console or change the working directory run serially as configured in [the test assembly](../src/CryptStr.Tests/TestAssemblyConfiguration.cs).
- Package restore and dependency audit use configured NuGet sources. Installation verification uses the locally built package in an isolated tool directory. Runtime verification requires no service credentials, database, or network test double.

## Quality gates and criteria

| Order | Gate | Decision and passing criteria |
| --- | --- | --- |
| 1 | Formatting | Adopt `dotnet format src/CryptStr.slnx --verify-no-changes --no-restore` after restore. The command must report zero required changes. The SDK formatter and solution settings define applicable rules. |
| 2 | Lint, type checking, and build | Adopt a Release build and tool packaging with the .NET SDK. Build and pack must succeed with no compiler or analyzer errors. [The projects in the solution](../src/CryptStr.slnx) define the build settings. |
| 3 | Unit tests | Adopt `dotnet test` for [the xUnit project](../src/CryptStr.Tests/CryptStr.Tests.csproj) in Release. All applicable unit tests must pass. The shared coverage criterion below applies. |
| 4 | Integration tests | Adopt the integration checks in the same xUnit project and separate CLI process checks for command behavior. All applicable checks must pass. The shared coverage criterion applies to tests run under the test collector. |
| 5 | Scenario tests | Adopt a PowerShell-driven run of the installed tool against the business requirements, using a temporary working directory. The generated file, captured ciphertext, and recovered text must satisfy every applicable acceptance criterion. Run this check separately from coverage collection. |
| 6 | Mutation tests | Outside the required gate. For this small CLI, targeted assertions, integration coverage, and review of failure paths provide the routine check. A mutation score would require maintaining a separate runner and exclusion policy. |
| 7 | Security verification | Adopt SDK analyzer checks and NuGet vulnerability auditing of direct and transitive dependencies. Review security analyzer findings and block high or critical findings, including advisories from `dotnet package list --project src/CryptStr.slnx --vulnerable --include-transitive`. Record and review moderate and low findings. Any exception requires reviewer approval and a recorded advisory or rule ID, rationale, and review date. Sanitizers are outside the gate because this repository ships managed code and uses platform cryptographic providers. |

Collect combined unit and in-process integration coverage with Coverlet, using `--collect "XPlat Code Coverage"` and [coverage.runsettings](../src/CryptStr.Tests/coverage.runsettings). Require 100% line and branch coverage of the instrumented CryptStr code. The settings exclude ConsoleAppFramework-generated source. Process-level integration checks, scenario runs and acceptance runs remain outside the reported coverage, so their results must be recorded separately.

## Exit criteria

Before an implementation PR moves to Ready for review, all applicable required gates must pass. Record the command outcomes and coverage, review architectural constraints, and list any unverified environment or acceptance condition with the reason. Provide the installed-tool results to the reviewer for acceptance. A required gate without evidence remains unverified.

## Priority risks and verification limits

- Round-trip checks can pass even if both transformations change incompatibly. Use independently produced or previously released ciphertext fixtures to check the persisted format and legacy recovery when changing encoding or providers.
- Output diagnostics share standard output with successful values. Process checks are required to verify that callers can distinguish each result through the exit code. In-process checks alone do not verify command binding or installed-tool behavior.
- Working-directory permissions, interrupted writes, console encoding, and provider behavior can vary by platform. A pass on one workstation applies to that environment. Record any other target environment as unverified until exercised.
- The repository has no automated installed-tool scenario suite. Record the PowerShell scenario outcome separately. Coverage applies only to measured code. It cannot establish ciphertext authenticity, verify every compatible historical release, or certify cryptographic security.
