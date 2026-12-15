.DEFAULT_GOAL := help

solution := src/CryptStr.slnx
tool_project := src/CryptStr/CryptStr.csproj
test_project := src/CryptStr.Tests/CryptStr.Tests.csproj
coverage_settings := src/CryptStr.Tests/coverage.runsettings
configuration := Release

.PHONY: help restore build test coverage format-check security-audit quality-gate pack check
# Coverlet instruments the build outputs also used by test and pack.
.NOTPARALLEL:

help:
	@echo make restore         Restore NuGet dependencies
	@echo make build           Build the solution in Release configuration
	@echo make test            Run all xUnit tests including out-of-process CLI system tests
	@echo make coverage        Run unit/integration tests and enforce 100% line/branch coverage
	@echo make format-check    Verify source formatting
	@echo make security-audit  Audit direct and transitive NuGet packages for vulnerabilities
	@echo make quality-gate    Run quality gates from format check through security audit
	@echo make pack            Create the NuGet tool package in artifacts/packages/
	@echo make check           Run quality gates and create the NuGet tool package

restore:
	dotnet restore $(solution)

build: restore
	dotnet build $(solution) --configuration $(configuration) --no-restore

test: build
	dotnet test $(test_project) --configuration $(configuration) --no-build --no-restore

coverage: build
	rm -rf artifacts/coverage
	dotnet test $(test_project) --configuration $(configuration) --no-build --no-restore --filter "Category!=System" --collect "XPlat Code Coverage" --settings $(coverage_settings) --results-directory artifacts/coverage
	python3 -c 'import glob, sys, xml.etree.ElementTree as ET; files = glob.glob("artifacts/coverage/**/coverage.cobertura.xml", recursive=True); assert len(files) == 1, f"Expected 1 Cobertura report, found {len(files)}"; root = ET.parse(files[0]).getroot(); pkgs = [p for p in root.findall("./packages/package") if p.attrib.get("name") == "CryptStr"]; assert len(pkgs) == 1, "CryptStr package not found in coverage report"; pkg = pkgs[0]; lr = float(pkg.attrib["line-rate"]); br = float(pkg.attrib["branch-rate"]); print(f"CryptStr coverage: line={lr*100:.2f}%, branch={br*100:.2f}%"); sys.exit(0 if lr == 1.0 and br == 1.0 else 1)'

format-check: restore
	dotnet format $(solution) --verify-no-changes --no-restore

security-audit: restore
	@set -eu; \
	out=$$(dotnet package list --project $(solution) --vulnerable --include-transitive --format json); \
	python3 -c 'import json, sys; data = json.loads(sys.argv[1]); projects = data.get("projects", []); assert len(projects) > 0, "No projects returned by vulnerability audit"; findings = [(proj.get("path"), pkg.get("id"), pkg.get("resolvedVersion"), str(v.get("severity", "Unknown")), v.get("advisoryurl", "")) for proj in projects for fw in proj.get("frameworks", []) for key in ("topLevelPackages", "transitivePackages") for pkg in fw.get(key, []) for v in pkg.get("vulnerabilities", [])]; fmt = lambda f: f"{f[0]}: {f[1]} {f[2]} [{f[3]}] {f[4]}"; notes = [fmt(f) for f in findings if f[3] in ("Moderate", "Low")]; fail = [fmt(f) for f in findings if f[3] not in ("Moderate", "Low")]; notes and print("\n".join(notes)); print("NuGet vulnerability audit passed (0 High/Critical findings).") if not fail else (print("Vulnerability gate failed:\n" + "\n".join(fail), file=sys.stderr), sys.exit(1))' "$$out"

quality-gate: format-check build test coverage security-audit

pack: build
	dotnet pack $(tool_project) --configuration $(configuration) --no-build --no-restore --output artifacts/packages

check: quality-gate pack
