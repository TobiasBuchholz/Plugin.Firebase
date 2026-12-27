# App Check

Firebase App Check helps protect backend resources from abuse by ensuring requests come from your authentic app.

## Installation
### Nuget
> Install-Package Plugin.Firebase.AppCheck

## Setup

- Follow the instructions for the [basic setup](https://github.com/TobiasBuchholz/Plugin.Firebase/blob/master/README.md#basic-setup).
- Call `CrossFirebaseAppCheck.Current.Configure(options)` **before** `CrossFirebase.Initialize()`. This order works with App Check 4.0.0 and the next release. On iOS, 4.0.0 installs the factory through the Core initialization hook. The next release sets it immediately. On Android, installation runs after the default app is initialized.

```c#
using Plugin.Firebase.AppCheck;

CrossFirebaseAppCheck.Current.Configure(AppCheckOptions.Debug);
#if IOS
CrossFirebase.Initialize();                            // the default app reads the factory here
#elif ANDROID
CrossFirebase.Initialize(activity, activityProvider);  // the hook installs the factory here
#endif
```

The sections on [changing providers on Android](#changing-the-provider-after-initialization-android) and [late configuration on iOS](#configuring-after-initialization-ios) describe the **next App Check release**. In 4.0.0, a later `Configure()` call can return without changing the installed provider. Select the provider before startup instead.

### Providers
| Provider | Platforms | Typical usage |
|---|---|---|
| `Disabled` | All | No provider installed. The default on Android. On iOS, configure `Disabled` before initialization to override the [native default](https://github.com/firebase/firebase-ios-sdk/blob/12.19.3/FirebaseAppCheck/Sources/DefaultProviderFactory/FIRDefaultProviderFactory.m#L25-L43) (with Firebase iOS SDK 12.19.3, debug provider on simulators and DeviceCheck on devices). |
| `Debug` | iOS, Android | Development / CI — prints a debug token to the console |
| `DeviceCheck` | iOS | Production fallback on older devices |
| `AppAttest` | iOS (14+) | Production (preferred on iOS) |
| `PlayIntegrity` | Android | Production (required for Google Play) |

Configuring a provider that is not supported on the current platform throws a `NotSupportedException`.

### Changing the provider after initialization (Android)

On Android, `Configure()` maps to the native `FirebaseAppCheck.installAppCheckProviderFactory()`, which may be called at any time after Firebase is initialized:

- Configuring `Debug` or `PlayIntegrity` after `CrossFirebase.Initialize()` installs that provider factory right away, in place of any factory installed before. Configuring the provider that is already installed does nothing. The plugin only tracks factories it installed itself, so it doesn't see one installed directly through the native binding.
- The native SDK has no API to remove an installed provider factory. While one is installed on the default Firebase app, `Configure(AppCheckOptions.Disabled)` throws an `InvalidOperationException`, and the provider stays active until the app process restarts. To run without App Check, don't configure a provider in that process.
- Android can recreate the activity without restarting the process (for example after a language or font-size change), so code in `OnCreate` runs again. A `Configure(AppCheckOptions.Disabled)` there throws if an earlier activity in the same process installed a provider, even when it comes before `CrossFirebase.Initialize()`. Catch the exception there to keep the installed provider.
- If you first call `Configure()` after Android initialization, the hook runs once immediately. If you later delete and recreate the default app, call `Configure()` again after the replacement exists. A call made while the app is missing can leave the replacement without a provider ([#877](https://github.com/TobiasBuchholz/Plugin.Firebase/issues/877)).
- Configuring `Disabled` while no provider factory is installed does not throw. Before the first `CrossFirebase.Initialize()`, it replaces a provider that was configured earlier. A factory belongs to the Firebase app it was installed on, so after that app is deleted, `Disabled` is accepted again.

```c#
CrossFirebase.Initialize(activity, activityProvider);
CrossFirebaseAppCheck.Current.Configure(AppCheckOptions.Debug);          // installs the debug provider factory
CrossFirebaseAppCheck.Current.Configure(AppCheckOptions.PlayIntegrity);  // replaces it with Play Integrity
CrossFirebaseAppCheck.Current.Configure(AppCheckOptions.Disabled);       // throws InvalidOperationException
```

### Configuring after initialization (iOS)

On iOS, `Configure()` maps to the native `AppCheck.setAppCheckProviderFactory()`. The native SDK reads the factory only when Firebase configures an app, so it has to be set before `CrossFirebase.Initialize()` ([#699](https://github.com/TobiasBuchholz/Plugin.Firebase/issues/699)):

- Before the default Firebase app exists, `Configure()` sets the factory right away, so the default app gets it whether Firebase is configured by `CrossFirebase.Initialize()` or by the native `Firebase.Core.App.Configure()`.
- Once the default Firebase app is configured, configuring the provider the plugin set for it does nothing, and any other provider throws an `InvalidOperationException`.
- If the plugin installed no provider before the default app was configured, every `Configure()` call throws, because the plugin doesn't know which provider is in effect. The native default provider or a factory set through the native binding may be in effect. This happens, for example, when App Check wasn't configured before Firebase was initialized.
- Like Android, the plugin manages the provider of the default app only. A secondary app configured later with `CrossFirebase.Initialize(name, options)` gets the same provider factory as the default app.
- If initialization failed before the default app was configured, or the default app was deleted, `Configure()` can change the provider again, and the next app configuration reads it.
- Call `Configure()` before initializing Firebase, not concurrently with it on another thread. A factory set while the native configure call is running on another thread may miss the default app.
- To find out whether the default app exists, the plugin calls FirebaseCore's internal `+[FIRApp isDefaultAppConfigured]`, the check Firebase's own SDKs use, which logs nothing. Only if a FirebaseCore version lacks that method does it fall back to `FirebaseApp.app()`. That call logs `[FirebaseCore][I-COR000003] The default Firebase app has not yet been configured` when `Configure()` runs before `CrossFirebase.Initialize()`, which is harmless.

```c#
CrossFirebaseAppCheck.Current.Configure(AppCheckOptions.Debug);       // sets the native provider factory
CrossFirebase.Initialize();
CrossFirebaseAppCheck.Current.Configure(AppCheckOptions.Debug);       // does nothing
CrossFirebaseAppCheck.Current.Configure(AppCheckOptions.AppAttest);   // throws InvalidOperationException
```

### iOS — `Cannot instantiate FIRAppCheck` log message

When App Check is configured with `AppCheckOptions.Disabled`, the plugin explicitly clears the native provider factory by calling `SetAppCheckProviderFactory(null)` before `FirebaseApp.Configure()`. The native Firebase iOS SDK then logs:

```
[FirebaseAppCheck][I-FAA002001] Cannot instantiate `FIRAppCheck` for app: __FIRAPP_DEFAULT
without a provider factory. Please register a provider factory using
`AppCheck.setAppCheckProviderFactory(_ ,forAppName:)` method.
```

**This is expected and harmless.** It confirms that App Check is properly disabled — no provider factory is installed, so no App Check tokens are generated or attached to requests.

### iOS enablement
App Check for iOS uses `AdamE.Firebase.iOS.AppCheck`.
Make sure your NuGet sources include the feed where that package is published (see [GoogleApisForiOSComponents](https://github.com/AdamEssenmacher/GoogleApisForiOSComponents)).

### iOS App Attest: capability + entitlements (and sandbox gotcha)

If you use `AppCheckOptions.AppAttest`, iOS requires:

1. Apple Developer capability enabled for your Bundle ID:
   - Enable **App Attest** for the app identifier, then regenerate the provisioning profile.
   - If you see two checkboxes (App Attest / App Attest Opt-In), pick **App Attest** for the normal Firebase App Check flow.
2. Entitlements include the App Attest environment:
   - `com.apple.developer.devicecheck.appattest-environment` = `production` (for TestFlight / App Store builds)
   - For DEV testing with a Development provisioning profile you may need `development`.

Firebase note (important during beta / rollout phases):
- Some App Check configurations only accept tokens generated in the **production** App Attest environment, and will reject sandbox tokens with `403 PERMISSION_DENIED / App attestation failed`.
  - Firebase doc excerpt: "App Check does not currently accept tokens generated in the App Attest sandbox environment."

Playground note:
- Ensure `GoogleService-Info.plist` matches the Playground Bundle ID and the Firebase project where App Check is configured. A mismatch commonly looks like 403 errors (or Firebase configure errors if the plist is missing).

### Android — native library packaging

.NET Android apps embed native `.so` files in the APK/AAB. If these files are compressed during packaging, the monodroid runtime crashes at startup with:

```
F monodroid: ALL entries in APK named `lib/arm64-v8a/` MUST be STORED.
```

This is **not** an App Check bug — it can happen whenever a new NuGet adds native interop libraries (like the Firebase AppCheck SDK). The fix is a single MSBuild property in your `.csproj`:

```xml
<PropertyGroup Condition="$([MSBuild]::GetTargetPlatformIdentifier('$(TargetFramework)')) == 'android'">
  <!-- Prevent compression of .so / .dll inside the APK/AAB -->
  <AndroidStoreUncompressedFileExtensions>so;dll</AndroidStoreUncompressedFileExtensions>
</PropertyGroup>
```

This is the standard .NET Android MSBuild property. It works with both APK and AAB formats and is compatible with Google Play requirements.

> **Do NOT use** `AndroidPackageFormat=apk` or `EmbedAssembliesIntoApk=true` as a workaround for this issue — those properties serve different purposes (debug speed, distribution format) and are not needed to fix native library compression.

See also the [sample Playground project](../sample/Playground/Playground.csproj) for a working reference.

## Upgrading to App Check 5.0

Removing the static `Configure` and `GetTokenAsync` methods breaks source and binary compatibility.
You can migrate on 4.x using `CrossFirebaseAppCheck.Current` or an injected `IFirebaseAppCheck`.
Callers already using the interface aren't affected by this removal, but `Configure` and `Dispose` also behave
differently. For example, on iOS, configuring App Check after `CrossFirebase.Initialize()` can now throw. Check the
[migration notes](#next-release-migration-notes) before upgrading.

Keep the same provider options and configure the provider before initializing Firebase.
Token requests still default to `forceRefresh: false`.

```diff
- CrossFirebaseAppCheck.Configure(options);
+ CrossFirebaseAppCheck.Current.Configure(options);
  CrossFirebase.Initialize(...);

- var token = await CrossFirebaseAppCheck.GetTokenAsync();
+ var token = await CrossFirebaseAppCheck.Current.GetTokenAsync();

- var freshToken = await CrossFirebaseAppCheck.GetTokenAsync(forceRefresh: true);
+ var freshToken = await CrossFirebaseAppCheck.Current.GetTokenAsync(forceRefresh: true);
```

**Rebuild libraries that call the removed methods** after updating their source. Existing binaries can throw
`MissingMethodException` at runtime. If you use the deprecated `Plugin.Firebase` bundle,
[migrate to component packages](https://github.com/TobiasBuchholz/Plugin.Firebase/blob/development/docs/bundled.md#app-check) before upgrading.

## Next-release migration notes

On Android, `CrossFirebaseAppCheck.Current.Configure` now reaches the native SDK after initialization, and fails explicitly where the native SDK can't do what was asked:

- Configuring `Debug` or `PlayIntegrity` after `CrossFirebase.Initialize()` installs that provider factory. Previously only the first provider was installed and later changes were silently ignored.
- Configuring `Disabled` while a provider factory is installed throws `InvalidOperationException`. Previously the call succeeded but the provider stayed active.
- `DeviceCheck` and `AppAttest` throw `NotSupportedException` from `Configure` itself. Previously, when configured before initialization, the exception came from `CrossFirebase.Initialize()`.
- `CrossFirebaseAppCheck.Dispose()` no longer cancels a provider configured before initialization. Configure `Disabled` instead.
- Configuring the provider that is already installed does nothing.

On iOS, `CrossFirebaseAppCheck.Current.Configure` now fails explicitly instead of being silently ignored when it can't take effect:

- Once the default Firebase app is configured, configuring the provider the plugin installed does nothing. Any other provider throws `InvalidOperationException`, and so does every provider when the plugin installed none, since the native default provider may be in effect. Previously every call succeeded, but the provider was never installed. Apps that configure App Check after `CrossFirebase.Initialize()` used to start and now throw; move the call before `CrossFirebase.Initialize()`.
- The plugin now manages the provider of the default app only, as on Android. Previously, `Configure(X)` after the default app existed, followed by `CrossFirebase.Initialize(name, options)` for a secondary app, gave the secondary app provider `X`. Now that `Configure` call throws, so it no longer changes the provider of the secondary app.
- `PlayIntegrity` throws `NotSupportedException` from `Configure` itself. Previously, when configured before initialization, the exception came from `CrossFirebase.Initialize()` before Firebase was configured; after initialization, the call was silently ignored.
- `CrossFirebaseAppCheck.Dispose()` no longer cancels a provider configured before initialization, as on Android. Configure `Disabled` instead.
- `Configure` sets the native provider factory right away instead of from `CrossFirebase.Initialize()`. A provider configured before the native `Firebase.Core.App.Configure()` now takes effect; previously it was silently ignored.
