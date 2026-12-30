# CI/CD Guidance

This repo targets multiple TFMs (`net10.0`, `net10.0-android`, `net10.0-ios` and the matching `net11.0`
frameworks). The repository runs the shared unit tests on both .NET 10 and .NET 11 in one Linux job.

## Suggested CI stages
1) **Restore + build (net10.0 and net11.0)**
   Fast validation on Linux/Windows runners.

2) **Unit tests (net10.0 and net11.0)**
   Test each runtime with its matching plugin assemblies.

3) **Android build (optional)**  
   Requires Android SDK, JDK 21, and `dotnet workload restore`.

4) **iOS build (optional)**  
   Class libraries compile on Windows or macOS with the iOS workload. Building or running an app requires macOS and
   Xcode.

5) **Integration tests (manual/device)**  
   Run on real devices using local Firebase configs.

## Example GitHub Actions steps (snippet)
This lightweight example intentionally runs only `net10.0`. Set `TargetFrameworks` on both restore and test
to limit the referenced plugin projects to the same framework and avoid requiring mobile workloads.
The standalone Auth commands also disable workload resolution so they can run without the workload set pinned in the root `global.json`.
Keep workload resolution enabled for Android and iOS builds.

```
- uses: actions/setup-dotnet@v5
  with:
    # global.json selects the .NET 11 SDK; the net10.0 unit tests run on the .NET 10 runtime.
    dotnet-version: |
      10.x
      11.x
- run: dotnet restore tests/Plugin.Firebase.UnitTests/Plugin.Firebase.UnitTests.csproj -p:TargetFrameworks=net10.0
- run: dotnet restore src/Auth/Auth.csproj -p:TargetFrameworks=net10.0 -p:MSBuildEnableWorkloadResolver=false
- run: dotnet build src/Auth/Auth.csproj -c Release -f net10.0 -p:TargetFrameworks=net10.0 -p:MSBuildEnableWorkloadResolver=false --no-restore
- run: dotnet test tests/Plugin.Firebase.UnitTests/Plugin.Firebase.UnitTests.csproj -c Release -f net10.0 -p:TargetFrameworks=net10.0 --no-restore
```

## Publishing
There is no publish workflow in this repository. To pack the component packages locally, see
[Publishing a local debug pack](BUILDING.md#publishing-a-local-debug-pack--local).

## Dependency updates
Dependabot is configured in `.github/dependabot.yml`:

- **GitHub Actions**: one grouped pull request per month.
- **npm** (`tests/cloud-functions/functions`, `sample/playground-functions/functions`): grouped
  security updates only. These folders back the emulator tests and the sample app and are not
  part of any published package. Upgrade `firebase-admin` / `firebase-functions` majors by hand.
- **NuGet**: unit test tooling only (`tests/Plugin.Firebase.UnitTests`). The native Firebase
  bindings referenced from `src/` are bumped manually because they track the public API surface.

`tests/Plugin.Firebase.UnitTests/global.json` exists for Dependabot. Its updater evaluates the
project from that folder without the pinned workload set installed, and the `workloadVersion`
in the root `global.json` makes that evaluation fail, so no packages are found. The nested file
selects the same SDK without `workloadVersion`. Keep its `sdk` values in step with the root
`global.json` when bumping the SDK.

To clear npm advisories locally without changing `package.json`:
```
npm audit fix --package-lock-only
```
Then run `npm ci` and `npm run build` in the same folder before committing.

## Repository workflows
- CI (`.github/workflows/ci.yml`) runs on pull requests, on pushes to `master` and `development` (including merges), and on demand.
  - `build` (Windows): all packages for every target framework, and the shared implementation check
  - `test` (Linux): unit tests on .NET 10 and .NET 11, CloudMessaging trimming and Crashlytics compatibility
- Emulator integration tests (pull requests and manual): `.github/workflows/integration-emulators.yml`
- Sample app builds (manual): `.github/workflows/sample-android.yml`, `.github/workflows/sample-ios.yml`

To validate the tip of `development` manually, run `gh workflow run ci.yml --ref development`.
For a release, replace `development` with the branch or tag pointing to the release commit.
Run `integration-emulators.yml` separately with the same `--ref` for device coverage.
Check that each run's commit SHA matches the intended commit.
