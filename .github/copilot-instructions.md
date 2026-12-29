# Copilot instructions

This repository is public open source. Keep contributions generic and reusable.
Do **not** include app-specific business context, private data, secrets, or tokens.

## Scope
- [Confirm the target](../CONTRIBUTING.md#choose-the-pr-target) before editing. Use the actual PR base repository and branch or the designated target for new work. Resolve any ambiguity first.
- Fetch from the matching remote. Compare the merge base with `HEAD` for committed changes and inspect staged, unstaged and untracked files separately.
- Prefer small, reviewable changes.
- Follow the [API design principles](../CONTRIBUTING.md#api-design-principles): mirror the native APIs and don't invent behavior.
- For public API changes, follow [Breaking changes](../CONTRIBUTING.md#breaking-changes): prefer the right shape to compatibility, don't stage a break, and write a migration note.
- If you change behavior or APIs, update the relevant docs in `docs/` and/or `README.md`.

## Build & test
- Use the .NET SDK version from `global.json`.
- [Format only the files in scope](../CONTRIBUTING.md#formatting-modified-files). [Refresh dependent branches](../CONTRIBUTING.md#refresh-a-dependent-branch) after a prerequisite lands and validate the combined tree.
- Unit tests: `dotnet test tests/Plugin.Firebase.UnitTests/Plugin.Firebase.UnitTests.csproj`

## Pull requests
- Prepare the scoped change, tests and docs. [Set the base explicitly](../CONTRIBUTING.md#pr-expectations), link the issue and tracker, and report validation results, gaps and new versus inherited warnings.
- Leave review requests and merges to the maintainer. The staging maintainer manages reviews and squash-merges focused PRs into staging.

## Platform notes
Most projects are multi-targeted (`net10.0`, `net10.0-android`, `net10.0-ios` and the matching `net11.0` frameworks).
Prefer validating `net10.0` in CI unless platform-specific changes require more.

## Integration tests
- Before editing `tests/Plugin.Firebase.IntegrationTests`, read `tests/Plugin.Firebase.IntegrationTests/README.md`.
- Use `tests/Plugin.Firebase.IntegrationTests/ACCEPTANCE_COVERAGE.md` as the package coverage checklist.
- Keep emulator-backed coverage automatic and real-backend, destructive, paid, or externally delivered checks opt-in.
- Run `scripts/check-integration-coverage.rb` after adding, renaming, moving, or splitting fixtures.
