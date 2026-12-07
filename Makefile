.DEFAULT_GOAL := help

solution := src/CryptStr.slnx
tool_project := src/CryptStr/CryptStr.csproj
test_project := src/CryptStr.Tests/CryptStr.Tests.csproj
coverage_settings := src/CryptStr.Tests/coverage.runsettings
configuration := Release

.PHONY: help restore build test coverage format-check pack check
# Coverlet instruments the build outputs also used by test and pack.
.NOTPARALLEL:

help:
	@echo make restore       Restore NuGet dependencies
	@echo make build         Build the solution in Release configuration
	@echo make test          Run the xUnit tests
	@echo make coverage      Run the tests and collect coverage in artifacts/coverage/
	@echo make format-check  Verify source formatting
	@echo make pack          Create the NuGet tool package in artifacts/packages/
	@echo make check         Run formatting verification, tests, and packaging

restore:
	dotnet restore $(solution)

build: restore
	dotnet build $(solution) --configuration $(configuration) --no-restore

test: build
	dotnet test $(test_project) --configuration $(configuration) --no-build --no-restore

coverage: build
	dotnet test $(test_project) --configuration $(configuration) --no-build --no-restore --collect "XPlat Code Coverage" --settings $(coverage_settings) --results-directory artifacts/coverage

format-check: restore
	dotnet format $(solution) --verify-no-changes --no-restore

pack: build
	dotnet pack $(tool_project) --configuration $(configuration) --no-build --no-restore --output artifacts/packages

check: format-check test pack
