# Repository Instructions

## Design Documents

Read `docs/architecture.md` (and the other design documents under `docs/`) before making architectural or behavioral changes:

- Architecture & ADRs: `docs/architecture.md` (`docs/adr/`)
- Requirements & scenarios: `docs/requirements.md` (`docs/scenarios/`)
- Specification: `docs/specification.md`
- Test plan & quality gates: `docs/tests.md`

## Commands

Agents must run the corresponding Makefile target from the repository root so each task uses the repository's standard configuration and prerequisites.

- Restore dependencies: `make restore`
- Format check: `make format-check`
- Build: `make build`
- Test (unit, module integration, and out-of-process CLI system tests): `make test`
- Coverage (unit and module integration tests, enforcing 100% line and branch coverage): `make coverage`
- Security audit (NuGet direct and transitive vulnerability check): `make security-audit`
- Quality gates (format, build, test, coverage, security audit): `make quality-gate`
- Package the .NET tool: `make pack`
- Run quality gates and package the .NET tool: `make check`
