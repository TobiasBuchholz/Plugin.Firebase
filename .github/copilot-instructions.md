# Copilot instructions

This repository is public open source. Keep contributions generic and reusable.
Do **not** include app-specific business context, private data, secrets, or tokens.

## Scope
- Prefer small, reviewable changes.
- Follow the [API design principles](../CONTRIBUTING.md#api-design-principles): mirror the native APIs and don't invent behavior.
- For public API changes, follow [Breaking changes](../CONTRIBUTING.md#breaking-changes): prefer the right shape to compatibility, don't stage a break, and write a migration note.
- If you change behavior or APIs, update the relevant docs in `docs/` and/or `README.md`.

## Build & test
- Use the .NET SDK version from `global.json`.
- Format before PRs: `dotnet format Plugin.Firebase.sln`
- Unit tests: `dotnet test tests/Plugin.Firebase.UnitTests/Plugin.Firebase.UnitTests.csproj`

## Platform notes
Most projects are multi-targeted (`net10.0`, `net10.0-android`, `net10.0-ios` and the matching `net11.0` frameworks).
Prefer validating `net10.0` in CI unless platform-specific changes require more.

## Integration tests
- Before editing `tests/Plugin.Firebase.IntegrationTests`, read `tests/Plugin.Firebase.IntegrationTests/README.md`.
- Use `tests/Plugin.Firebase.IntegrationTests/ACCEPTANCE_COVERAGE.md` as the package coverage checklist.
- Keep emulator-backed coverage automatic and real-backend, destructive, paid, or externally delivered checks opt-in.
- Run `scripts/check-integration-coverage.rb` after adding, renaming, moving, or splitting fixtures.
