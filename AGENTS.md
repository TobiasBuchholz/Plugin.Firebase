# Plugin.Firebase — AI Collaboration Guide

This repository is public open source. Keep all contributions generic and reusable.
Do **not** include private app details, proprietary business context, or secrets.

**See [CONTRIBUTING.md](CONTRIBUTING.md) for the complete contribution guide**, including design philosophy, API principles, versioning, and PR expectations.

## Repository map
- `src/`: Package implementations (multi-targeted `net10.0`, `net10.0-android`, `net10.0-ios` and the matching `net11.0` frameworks)
- `docs/`: Feature docs and setup guides
- `sample/`: MAUI sample app
- `tests/`: Integration test harness (runs on device)

## Key guardrails
- **Thin wrapper philosophy**: Favor 1:1 mappings of native APIs. See [Design Philosophy](CONTRIBUTING.md#design-philosophy-thin-wrapper).
- **No invented behavior**: no plugin state, guards, fallbacks, constructed errors or workarounds for native SDK defects. The only state allowed is what a task needs in order to complete. See [API design principles](CONTRIBUTING.md#api-design-principles).
- **Breaking changes**: prefer the right shape to compatibility and don't stage a break. See [Breaking changes](CONTRIBUTING.md#breaking-changes).
- Follow `.editorconfig` and [format only the changed files](CONTRIBUTING.md#formatting-modified-files) before PRs.
- Never commit secrets (Firebase config files, signing keys, tokens).
- Keep changes minimal and scoped; avoid app-specific assumptions.
- Update docs and tests for behavior changes.

## Quick build & test
- Restore: `dotnet restore Plugin.Firebase.sln`
- Build (all TFMs): `dotnet build Plugin.Firebase.sln -c Release`
- Build only `net10.0` (no mobile workloads): `dotnet build src/Auth/Auth.csproj -c Release -f net10.0 -p:TargetFrameworks=net10.0 -p:MSBuildEnableWorkloadResolver=false`
- Unit tests: `dotnet test tests/Plugin.Firebase.UnitTests/Plugin.Firebase.UnitTests.csproj`
- Integration coverage audit: `scripts/check-integration-coverage.rb`
- Integration tests are device-only. See `BUILDING.md`.

## PR workflow
- [Confirm the target](CONTRIBUTING.md#choose-the-pr-target) before editing. Use the current PR base repository and branch or the designated target for new work. Resolve any ambiguity first.
- Fetch the target from the matching remote. Compare its merge base with `HEAD` for committed changes. Inspect staged, unstaged and untracked files separately. Exclude unrelated work from formatting and the PR.
- Prepare the scoped change, tests and docs. Set the PR base explicitly, link the issue and tracker, and report validation results, gaps and new versus inherited warnings. [Refresh dependent branches](CONTRIBUTING.md#refresh-a-dependent-branch) after a prerequisite lands and revalidate the combined tree.
- Leave review requests and merges to the maintainer. The staging maintainer manages reviews and squash-merges focused PRs into staging.

## AI workflow
1) **Understand the scope**: Read the relevant docs in `docs/` plus the target feature area in `src/`.
2) **Reference design principles**: Review [Design Philosophy](CONTRIBUTING.md#design-philosophy-thin-wrapper) and [API design principles](CONTRIBUTING.md#api-design-principles).
3) **Check native first**: Establish what each native SDK does from its reference or source, and say how you verified it (source reading, device run, or not verified). When a behavior looks wrong, check whether it sits on a concept the plugin invented before proposing a fix for the symptom.
4) **Propose change set**: Design a small, verifiable change before editing code.
5) **Keep it documented**: Ensure public API changes are explicit and documented per [Documentation](CONTRIBUTING.md#documentation).

## Integration test workflow
- Before changing `tests/Plugin.Firebase.IntegrationTests`, read `tests/Plugin.Firebase.IntegrationTests/README.md` and `tests/Plugin.Firebase.IntegrationTests/ACCEPTANCE_COVERAGE.md`.
- Keep tests close to native Firebase behavior; avoid app-specific policy, private project details, or hidden real-backend assumptions.
- Use the harness fact attributes, fixture metadata, resource scopes, and file layout documented in the integration test README.
- Update acceptance coverage and real-backend setup docs when public API coverage or backend requirements change.
- Run `scripts/check-integration-coverage.rb` after adding, renaming, moving, or splitting fixtures.

## Packaging & CI
- Local packaging: `docs/BUILDING.md`
- CI guidance: `docs/ci-cd.md`
- Workflows: `.github/workflows/ci.yml`, `.github/workflows/integration-emulators.yml`
