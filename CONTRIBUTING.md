# Contributing to Plugin.Firebase

Thanks for contributing! This repo is public OSS. Please keep contributions general and reusable.

## Design Philosophy: Thin Wrapper

Plugin.Firebase aims to be a thin, cross-platform wrapper around the native Firebase SDKs (via iOS/Android binding packages). When adding or changing APIs, prefer direct exposure of native concepts over higher-level convenience helpers.

**Goals:**
- Developers should rely on Firebase's official documentation without learning a separate ".NET Firebase" abstraction.
- Public surface area remains predictable and unsurprising.
- Maintenance and testing costs stay low by avoiding additional business logic ownership.

## Quick start
1) Fork the repo and create a feature branch.
2) Make focused, scoped changes aligned with the design philosophy.
3) Run formatting and relevant builds (see [Local Validation](#local-validation)).
4) Update docs if APIs change.
5) Add/adjust tests for behavior changes.
6) Open a PR with a clear description.

## Development guidelines

### Code style & format
- Follow `.editorconfig` rules.
- Format code before PRs: `dotnet format Plugin.Firebase.sln`
- Never commit secrets (Firebase configs, signing keys, tokens).
- Avoid app-specific or proprietary context in code and docs.

### API design principles

For every change, start from what the native SDKs do, and check it in the native reference or source.

**Mirror the native API**
- **Prefer 1:1 mappings** of native types, members, parameters and results. Use only light .NET conventions (PascalCase, `Async` suffix, `Task` for a completion callback).
- **Use the standard .NET type for a shared concept**, such as `System.Uri` where both SDKs take a URI or `HttpMethod` for an HTTP method. Don't replace a native parameter with a simpler one, such as a path string, that hides what the native call accepts.
- **Keep untyped native values untyped.** A value the SDKs return as "any" is an `object?`. Give numbers one rule for both platforms, by the native type and not by the value: `long` for a native integer, `double` for a native floating-point number, so that a stored `3.0` stays a `double`. Add no typed getters or conversion layers.
- **Avoid convenience helpers and overloads.** That covers a member that combines native operations, one that only reshapes its arguments, and one the native SDKs don't have.
- **Avoid "helpful" normalization** like trimming, treating whitespace as null, or default fallbacks.

**Don't invent behavior**
- **Keep no state, timing rules or guards of the plugin's own.** If the app would hold a value natively (an ID, a token, a credential), return it to the app. The one exception is what a task needs in order to complete, described in the task rule below.
- **Supply a required native argument only where the shared signature can't.** When a native call requires an argument, has no default for it, and the other platform has no such argument, the shared member may pass a fixed value. State the value in the XML docs and add an overload that takes the app's own. The value is only passed to the native call; the plugin builds no behavior on it.
- **Return what native returns.** Pass a null through or throw as the native SDK does. Don't substitute a default, an empty collection or a made-up value.
- **Report native errors as they are.** Don't construct an error that looks like a native one. Wrapping a native error in a `CrossPlatformFirebaseException` type that keeps the native details is fine, so that shared code can catch it. A package that has such a type wraps every exception the native SDK throws from a call, not only the Firebase ones, so that shared code never needs a platform exception type.
- **Don't work around native SDK defects.** Report them upstream. Don't reimplement a native call, and don't add a check the SDK doesn't make. One kind of check is fine: rejecting a type or value in the plugin's own conversion, because it has no native counterpart. That one SDK rejects an input is not a reason to add a check on the other platform.
- **Don't create a task that native has no callback for.** A task that stands for one native completion follows it: it completes when the native SDK calls back, and if the SDK never does, that is a native defect to report. Where the plugin turns native listener callbacks into tasks, every task it returns must complete. For example, when the SDK reports to the first caller only, a second caller gets the first caller's task, not one of its own. For this the plugin may keep the task and what completing it needs, such as the callbacks object and a deadline, and nothing more.

**Keep app code shared**

The plugin exists so that apps don't need platform-specific code such as `#if ANDROID`.
- **A plugin-owned type is fine when it only names or selects native things**, one to one and without behavior, so that shared code can express the choice. An enum of native providers is an example. A type that adds state, rules or errors is not. The exception types that wrap native errors, and the optional, best-effort `FirebaseAuthErrorClassifier` with its `FirebaseAuthFailure` result, are allowed on purpose.
- **Use one value mapping on both platforms.** Where the plugin converts between .NET and native values, both platforms use the same mapping, stated in the XML docs. Where the native SDKs themselves behave differently for the same call (events, results, side effects, errors), pass each through and state the difference in the public XML comments of the member and in the component docs. Don't synthesize an event, compute a value or alter the input to make them agree.
- **Mark a shared member that only one platform supports.** When a native capability exists on one platform only and its signature needs no native types, declare the member in `Shared/` with `[SupportedOSPlatform("android")]` or `[SupportedOSPlatform("ios")]`, and throw `NotSupportedException` on the other platform. The platform analyzer then reports CA1416 where the call can run on the unsupported platform, and accepts it inside `if (OperatingSystem.IsAndroid())` or `OperatingSystem.IsIOS()`. Don't emulate the capability on the platform that lacks it. A value property on a data object, such as a result, a snapshot or event args, carries the attribute and is null on the other platform. It doesn't throw.
- **Give platform-only interface members a default body.** A member whose signature uses a native type goes in the Android or iOS part of the interface and throws `NotSupportedException` by default, so an implementation compiled for `net10.0` still loads in apps. Members in `Shared/` stay abstract.

### Breaking changes
- **Prefer the right shape to compatibility.** A change that brings the API closer to the native SDKs is worth a breaking change. It takes a major version of the package.
- **Batch breaking changes.** When a package is taking a major version, make all of its known breaking changes in that version, so that consumers migrate once.
- **Don't stage a break.** Remove or replace the member. Don't keep an `[Obsolete]` copy or a compatibility path beside the replacement.
- **Add new members to the interface.** Don't use an extension method or a hidden interface to avoid changing a public interface.
- **Write a migration note** in the component docs for every breaking change to a published API, and call out a change of behavior that the compiler doesn't report. API that hasn't been published needs none.

## Versioning

Package versions are defined per project (`src/*/*.csproj` as `PackageVersion`).

In general, bump only the package(s) whose public surface changed. A major version bump to `Plugin.Firebase.Auth` does **not** automatically mean unrelated packages (for example `Plugin.Firebase.Firestore`) must be re-released.

Maintainers may prefer to handle version bumps as part of the release process. If you're unsure, leave versions unchanged and call it out explicitly in the PR.

## Testing & Validation

### Local validation
At minimum, validate compilation for the relevant targets:

```sh
dotnet build src/Auth/Auth.csproj -f net10.0 -p:TargetFrameworks=net10.0
dotnet build src/Auth/Auth.csproj -f net10.0-android -p:TargetFrameworks=net10.0-android
dotnet build src/Auth/Auth.csproj -f net10.0-ios -p:TargetFrameworks=net10.0-ios
```

If you change APIs used by integration tests:

```sh
dotnet build tests/Plugin.Firebase.IntegrationTests/Plugin.Firebase.IntegrationTests.csproj
```

### Integration testing
Integration tests require local Firebase config files and a real device or simulator. See `BUILDING.md` for setup and test commands.

### Manual testing with Playground sample
Use the [Playground](sample/Playground) sample app for manual integration testing and exploratory validation on device/simulator. The app demonstrates real-world Firebase API usage and serves as a live integration test ground. See [Documentation and samples](README.md#documentation-and-samples) in the README for the Firebase config files the sample needs, and `BUILDING.md` for build setup.

## Formatting modified files

Format all files changed on the current branch (compared to `origin/development`):
```sh
dotnet format Plugin.Firebase.sln --include $(git diff --name-only origin/development...HEAD)
```

Format only staged files (not yet committed):
```sh
dotnet format Plugin.Firebase.sln --include $(git diff --name-only --cached)
```

## PR Expectations

- **Keep PRs focused**: one feature or fix per PR.
- **Update docs** when public API changes (XML docs and `docs/*.md`).
- **Add/adjust tests** for behavior changes:
  - Unit tests for app-logic or adapters.
  - Integration tests for "does not throw" and basic native interop behavior.
- **Run local validation** before opening a PR.

## Documentation

If you change behavior or APIs, update the relevant docs:
- **Component docs**: `docs/*.md`
- **README**: `README.md`
- **XML docs**: Code comments (shown in IntelliSense)

In guides and XML docs:
- **Describe the current code in the present tense.** Comparisons with earlier versions and wording such as "in the next release" belong in the migration notes only.
- **Link the native reference for native behavior.** Don't restate what the Firebase docs say. Document what the plugin adds and where the platforms differ.
