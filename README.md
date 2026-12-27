# Plugin.Firebase

This is a wrapper library around the native Android and iOS Firebase SDKs which includes cross-platform APIs for most of the Firebase features. Documentation and the included sample app are MAUI-centric, but the plugin is also usable in compatible non-MAUI .NET 10 and .NET 11 mobile projects.

## Next release upgrade notes

- The packages target .NET 10 and .NET 11, including Android and iOS. Use the matching .NET MAUI version for MAUI apps. Compatible non-MAUI apps are also supported.
- The minimum Firebase iOS binding version is 12.19.3. The minimum OS versions are iOS 15 and Android API 23 (.NET 10) or API 24 (.NET 11).
- The bundled `Plugin.Firebase` package ends at 4.2.1. Follow the [bundle migration guide](docs/bundled.md) to switch to Core and the feature packages your app uses.
- Review the package-specific changes and migration guidance before upgrading: [Auth](https://github.com/TobiasBuchholz/Plugin.Firebase/blob/development/docs/auth.md), [Cloud Messaging](https://github.com/TobiasBuchholz/Plugin.Firebase/blob/development/docs/cloud_messaging.md), [Firestore](https://github.com/TobiasBuchholz/Plugin.Firebase/blob/development/docs/firestore.md), [Functions](https://github.com/TobiasBuchholz/Plugin.Firebase/blob/development/docs/functions.md), and [Storage](https://github.com/TobiasBuchholz/Plugin.Firebase/blob/development/docs/storage.md).

## v4.0 Upgrade Notes
- The experience of building projects using this plugin has been improved on Windows / Visual Studio. Issues related to hanging builds caused by XamarinBuildDownload and long path issues affecting iOS NuGet packages have been mitigated, if not commpletely resolved.
- MAUI-specific dependencies have been removed. This makes the plugin friendlier to non-MAUI mobile .NET projects.
  - Due to this change, it is now necessary to pass in an 'ActivityLocator' function when initializing the plugin on Android. (e.g., `() => Platform.CurrentActivity`)
- **Minimum** supported .NET version has been increased to .net9.0 (still compatible with .net10.0+)
- Mimimum supported iOS version has been increased to 15.
- Minimum supported Android version has been increased to 23.
- Minimum supported Firebase SDK versions have been increased to 12.5 (iOS) and BoM 33.0 (Android).
  - Due to this change, consumers should no longer need to explicitly manage AndroidX dependencies on latest MAUI 9 or 10. These could always be needed again in the future as MAUI dependencies shift, or due to conflicts with other plugins etc.

### Removed Auth provider implementations (Facebook, Apple, Google)
The discontinued v3 packages `Plugin.Firebase.Auth.Google` and `Plugin.Firebase.Auth.Facebook` are incompatible with `Plugin.Firebase.Auth` 5.0 and later. Remove them when upgrading.

For Google, Facebook, Apple and other providers, use the [native provider SDKs](https://firebase.google.com/docs/auth) in platform-specific code to obtain a Firebase credential. With `Plugin.Firebase.Auth` 5.0.1 and earlier, sign in through the native default Auth instance or link the credential through its current user. The plugin observes the resulting auth state. See [Native provider credentials](docs/auth.md#native-provider-credentials) for the platform entry points and the new methods in the next Auth release.

View the [v4.0 pull request](https://github.com/TobiasBuchholz/Plugin.Firebase/pull/553) for more information.

## Supported features

The guides on `development` include changes for the next release, including the .NET 10 and 11 package targets. Check the README of the NuGet version you installed for its supported APIs.

| Feature                                                                         | Plugin                                                                                                                       | Version                                                                                                                                                               |
|---------------------------------------------------------------------------------|------------------------------------------------------------------------------------------------------------------------------|-----------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| [Analytics](https://firebase.google.com/docs/analytics)                         | [Plugin.Firebase.Analytics](https://github.com/TobiasBuchholz/Plugin.Firebase/blob/development/docs/analytics.md)            | [![NuGet](https://img.shields.io/nuget/v/plugin.firebase.analytics.svg?maxAge=86400&style=flat)](https://www.nuget.org/packages/Plugin.Firebase.Analytics/)           |
| [Auth](https://firebase.google.com/docs/auth)                                   | [Plugin.Firebase.Auth](https://github.com/TobiasBuchholz/Plugin.Firebase/blob/development/docs/auth.md)                      | [![NuGet](https://img.shields.io/nuget/v/plugin.firebase.auth.svg?maxAge=86400&style=flat)](https://www.nuget.org/packages/Plugin.Firebase.Auth/)                     |
| [App Check](https://firebase.google.com/docs/app-check)                         | [Plugin.Firebase.AppCheck](https://github.com/TobiasBuchholz/Plugin.Firebase/blob/development/docs/app_check.md)             | [![NuGet](https://img.shields.io/nuget/v/plugin.firebase.appcheck.svg?maxAge=86400&style=flat)](https://www.nuget.org/packages/Plugin.Firebase.AppCheck/)             |
| [Cloud Messaging](https://firebase.google.com/docs/cloud-messaging)             | [Plugin.Firebase.CloudMessaging](https://github.com/TobiasBuchholz/Plugin.Firebase/blob/development/docs/cloud_messaging.md) | [![NuGet](https://img.shields.io/nuget/v/plugin.firebase.cloudmessaging.svg?maxAge=86400&style=flat)](https://www.nuget.org/packages/Plugin.Firebase.CloudMessaging/) |
| [Crashlytics](https://firebase.google.com/docs/crashlytics)                     | [Plugin.Firebase.Crashlytics](https://github.com/TobiasBuchholz/Plugin.Firebase/blob/development/docs/crashlytics.md)        | [![NuGet](https://img.shields.io/nuget/v/plugin.firebase.crashlytics.svg?maxAge=86400&style=flat)](https://www.nuget.org/packages/Plugin.Firebase.Crashlytics/)       |
| [Firestore](https://firebase.google.com/docs/firestore)                         | [Plugin.Firebase.Firestore](https://github.com/TobiasBuchholz/Plugin.Firebase/blob/development/docs/firestore.md)            | [![NuGet](https://img.shields.io/nuget/v/plugin.firebase.firestore.svg?maxAge=86400&style=flat)](https://www.nuget.org/packages/Plugin.Firebase.Firestore/)           |
| [Cloud Functions](https://firebase.google.com/docs/functions)                   | [Plugin.Firebase.Functions](https://github.com/TobiasBuchholz/Plugin.Firebase/blob/development/docs/functions.md)            | [![NuGet](https://img.shields.io/nuget/v/plugin.firebase.functions.svg?maxAge=86400&style=flat)](https://www.nuget.org/packages/Plugin.Firebase.Functions/)           |
| [Installations](https://firebase.google.com/docs/projects/manage-installations) | [Plugin.Firebase.Installations](https://github.com/TobiasBuchholz/Plugin.Firebase/blob/development/docs/installations.md)    | [![NuGet](https://img.shields.io/nuget/v/plugin.firebase.installations.svg?maxAge=86400&style=flat)](https://www.nuget.org/packages/Plugin.Firebase.Installations/)   |
| [Performance Monitoring](https://firebase.google.com/docs/perf-mon)             | [Plugin.Firebase.PerformanceMonitoring](https://github.com/TobiasBuchholz/Plugin.Firebase/blob/development/docs/performance_monitoring.md) | [![NuGet](https://img.shields.io/nuget/v/plugin.firebase.performancemonitoring.svg?maxAge=86400&style=flat)](https://www.nuget.org/packages/Plugin.Firebase.PerformanceMonitoring/) |
| [Remote Config](https://firebase.google.com/docs/remote-config)                 | [Plugin.Firebase.RemoteConfig](https://github.com/TobiasBuchholz/Plugin.Firebase/blob/development/docs/remote_config.md)     | [![NuGet](https://img.shields.io/nuget/v/plugin.firebase.remoteconfig.svg?maxAge=86400&style=flat)](https://www.nuget.org/packages/Plugin.Firebase.RemoteConfig/)     |
| [Storage](https://firebase.google.com/docs/storage)                             | [Plugin.Firebase.Storage](https://github.com/TobiasBuchholz/Plugin.Firebase/blob/development/docs/storage.md)                | [![NuGet](https://img.shields.io/nuget/v/plugin.firebase.storage.svg?maxAge=86400&style=flat)](https://www.nuget.org/packages/Plugin.Firebase.Storage/)               |
| All in one *(deprecated)*                                                        | [Plugin.Firebase](https://github.com/TobiasBuchholz/Plugin.Firebase/blob/development/docs/bundled.md)                        | [![NuGet](https://img.shields.io/nuget/v/plugin.firebase.svg?maxAge=86400&style=flat)](https://www.nuget.org/packages/Plugin.Firebase/)                               |

## Basic setup
This plugin is a thin wrapper around the native Firebase binding packages, which are, in turn, wrappers around the native platform SDKs. As such, developers should not primarily rely on documentation in this plugin for Firebase project configuration or SDK usage. [The official Firebase docs](https://firebase.google.com/docs) should be your primary Firebase resource.

1. Create a Firebase project in the [Firebase Console](https://console.firebase.google.com/), if you don't already have one. If you already have an existing Google project associated with your mobile app, click **Import Google Project**. Otherwise, click **Create New Project**.
2. Click **Add Firebase to your *[iOS|Android]* app** and follow the setup steps. If you're importing an existing Google project, this may happen automatically and you can just download the config file.
3. Add `[GoogleService-Info.plist|google-services.json]` file to your app project. On iOS, put `GoogleService-Info.plist` in the project root or in `Platforms/iOS/Resources/`, not directly in `Platforms/iOS/` (see [Troubleshooting](#ios-could-not-find-a-valid-googleservice-infoplist)).
4. Set `[GoogleService-Info.plist|google-services.json]` **build action** behaviour to `[Bundle Resource|GoogleServicesJson]` by Right clicking/Build Action.
5. **IMPORTANT (iOS only)** Check the Readme at [AdamEssenmacher/GoogleApisForiOSComponents](https://github.com/AdamEssenmacher/GoogleApisForiOSComponents) for additional setup steps that are required.
6. Additional setup instructions for individual components (e.g. Auth, Analytics, Firestore, etc.) are linked in the above table.

### Dependency Management
The native Firebase SDKs for both Android and iOS have their own set of dependencies--some of which are shared by other common Google libraries. To maximize compatibility and give developers the flexibility to choose from a range of compatible native SDK versions, this plugin's NuGet configuration specifies [version ranges](https://learn.microsoft.com/en-us/nuget/concepts/package-versioning?tabs=semver20sort#version-ranges) for the native SDK binding libraries. When resolving dependencies, NuGet's standard behavior is to resolve _minimum_ compatible versions. This ultimately means that developers are responsible for managing versions of the Firebase iOS/Android SDKs that are included in their projects. This is done by adding the appropriate `AdamE.Firebase.iOS.*` and `Xamarin.Firebase.*` NuGet package references to your project. This is not strictly required for the plugin to work, but it is recommended to ensure that you are using the latest versions of the Firebase SDKs, which may include bug fixes or performance improvements internal to the Firebase SDKs.

When new major versions of native SDKs are released, Plugin.Firebase _may or may not_ be compatible with them. It depends on whether or not breaking API changes have been introduced. In such cases, please open an issue (or PR) and the plugin will be updated to support the new version.

The native binding packages are published using a versioning scheme `[MAJOR].[MINOR].[PATCH].[REVISION]`. The MAJOR, MINOR, and PATCH version numbers mirror the native Firebase SDK versions. The REVISION number is incremented if the bindings themselves are updated. (Note: On Android, a '1' is prefixed to the MAJOR version. For example, native Android SDK 24.1.0 is published as 124.1.0.)

#### iOS Dependencies

Plugin.Firebase requires `AdamE.Firebase.iOS.*` binding packages version 12.19.3 or later.

When selecting package versions for iOS, best practice is to make sure that the MAJOR and MINOR versions match across all packages (e.g. 11.8.*.*). Then, for each package, select the latest PATCH.REVISION.

- AdamE.Firebase.iOS.Analytics
- AdamE.Firebase.iOS.Auth
- AdamE.Firebase.iOS.AppCheck
- AdamE.Firebase.iOS.CloudMessaging
- AdamE.Firebase.iOS.Core
- AdamE.Firebase.iOS.Crashlytics
- AdamE.Firebase.iOS.CloudFirestore
- AdamE.Firebase.iOS.CloudFunctions
- AdamE.Firebase.iOS.Installations
- AdamE.Firebase.iOS.PerformanceMonitoring
- AdamE.Firebase.iOS.RemoteConfig
- AdamE.Firebase.iOS.Storage

#### Android Dependencies

When selecting package versions for Android, best practice is to [choose a Firebase BoM](https://firebase.google.com/support/release-notes/android) and select matching package versions for each dependency. As examples, if you wish to use BoM version 33.0.0, then you would want to select Xamarin.Firebase.Auth v123.0.0 and Xamarin.Firebase.Perf v121.0.0. Microsoft does not publish a Xamarin.Firebase.Analytics binding for native firebase-analytics v22.0.0; the earliest available 22.0.x binding is Xamarin.Firebase.Analytics v122.0.2.

Plugin.Firebase 4.x defaults to Firebase BoM 33.0 as its minimum Android Firebase SDK line. Newer BoM lines, such as BoM 34.x / Crashlytics 20.x, should be adopted intentionally across the full Android Firebase dependency set rather than by upgrading one `Xamarin.Firebase.*` package in isolation.

The packages include `net10.0` and `net11.0` assets. On `net10.0-android` the minimum Android version is API 23 for every package. On `net11.0-android` it is API 24, the lowest level .NET 11 for Android supports. A `net10.0-android` app with a lower `SupportedOSPlatformVersion` fails to build in the Android manifest merger. Earlier Core, Firestore and Analytics versions still built at API 21, although API 23 has been the documented minimum since 4.0. With .NET MAUI 11, `Plugin.Firebase.Auth` needs one explicit AndroidX package reference on Android; see the [Auth setup](https://github.com/TobiasBuchholz/Plugin.Firebase/blob/development/docs/auth.md#android-specifics).

- Xamarin.Firebase.Analytics
- Xamarin.Firebase.Auth
- Xamarin.Firebase.AppCheck
- Xamarin.Firebase.Messaging
- Xamarin.Firebase.Common
- Xamarin.Firebase.Crashlytics
- Xamarin.Firebase.Firestore
- Xamarin.Firebase.Functions
- Xamarin.Firebase.Installations
- Xamarin.Firebase.Perf
- Xamarin.Firebase.Config
- Xamarin.Firebase.Storage

### MAUI Project Configuration
To get started add the `GoogleService-Info.plist` and the `google-services.json` files to the root folder of your project and include them in the .csproj file like this:

```xml
<ItemGroup Condition="$([MSBuild]::GetTargetPlatformIdentifier('$(TargetFramework)')) == 'android'">
    <GoogleServicesJson Include="google-services.json" />
</ItemGroup>

<ItemGroup Condition="$([MSBuild]::GetTargetPlatformIdentifier('$(TargetFramework)')) == 'ios'">
    <BundleResource Include="GoogleService-Info.plist" />
</ItemGroup>
```

If initialization on iOS fails because Firebase could not find a valid `GoogleService-Info.plist`, see [Troubleshooting](#ios-could-not-find-a-valid-googleservice-infoplist).

Initialize the plugin in your `MauiProgram.cs` like this:

```c#
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.LifecycleEvents;
using Plugin.Firebase.Auth;

#if IOS
using Plugin.Firebase.Core.Platforms.iOS;
#elif ANDROID
using Plugin.Firebase.Core.Platforms.Android;
#endif

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        return MauiApp
            .CreateBuilder()
            .UseMauiApp<App>()
            .RegisterFirebaseServices()
            .Build();
    }
    
    private static MauiAppBuilder RegisterFirebaseServices(this MauiAppBuilder builder)
    {
        builder.ConfigureLifecycleEvents(events => {
#if IOS
            events.AddiOS(iOS => iOS.WillFinishLaunching((_,__) => {
                CrossFirebase.Initialize();
                return false;
            }));
#elif ANDROID
            events.AddAndroid(android => android.OnCreate((activity, _) =>
                CrossFirebase.Initialize(activity, () => Platform.CurrentActivity)));
#endif
        });
        
        builder.Services.AddSingleton(_ => CrossFirebaseAuth.Current);
        return builder;
    }
    
}
```
This is the core setup used with the feature packages. The bundled `Plugin.Firebase` package is deprecated and gets no further versions; [docs/bundled.md](docs/bundled.md) explains how to move off it.

On both platforms, `CrossFirebase.Initialize` ignores `name` unless you also pass `firebaseOptions`. A named app alone does not create the default app.

Android calls `OnCreate` again when it recreates an activity. The example above can run each time. If you supply explicit `FirebaseOptions`, the native SDK rejects a second initialization with the same app name. For the default app, use `TryGetDefaultApp` (Core 4.1.0 or later) to pass your `options` only when the app is missing.

```csharp
CrossFirebase.Initialize(
    activity,
    () => Platform.CurrentActivity,
    CrossFirebase.TryGetDefaultApp(out var _) ? null : options);
```

Use `out var _` so the discard works even inside the `(activity, _)` callback above. This still updates the activity locator and runs the initialization hooks. An existing default app keeps its original options, including those loaded from resources. For a named app, check that specific name before initializing it.

Ensure the `ApplicationId` in your `.csproj` file matches the `bundle_id` and `package_name` inside of the `[GoogleService-Info.plist|google-services.json]` files:
```xml
<ApplicationId>com.example.myapp</ApplicationId>
```

The plugin doesn't support Windows or Mac catalyst, so either remove their targets from your `.csproj` file or use  [preprocessor directives](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/preprocessor-directives#conditional-compilation) and [MSBuild conditions](https://learn.microsoft.com/de-de/visualstudio/msbuild/msbuild-conditions?view=vs-2022), e.g:

```xml
<ItemGroup Condition="$([MSBuild]::GetTargetPlatformIdentifier('$(TargetFramework)')) == 'ios' OR $([MSBuild]::GetTargetPlatformIdentifier('$(TargetFramework)')) == 'android'">
    <PackageReference Include="Plugin.Firebase.Auth" Version="5.0.1" />
</ItemGroup>
```

Take a look at the [sample project](https://github.com/TobiasBuchholz/Plugin.Firebase/tree/development/sample/Playground) to get more information.

## Documentation and samples

In the [docs folder](https://github.com/TobiasBuchholz/Plugin.Firebase/blob/development/docs) you can find for every feature a designated readme file that describes the setup and usage of this feature or where to find more information.

In the [sample folder](https://github.com/TobiasBuchholz/Plugin.Firebase/blob/development/sample) you can find a sample MAUI project. This project serves as a base to play around with the plugin and to test features that are hard to test automatically (like Authentication or Cloud Messages). [playground-functions](https://github.com/TobiasBuchholz/Plugin.Firebase/blob/development/sample/playground-functions) is a Cloud Functions project and contains the code to enable sending Cloud Messages from the backend.

In the [tests folder](https://github.com/TobiasBuchholz/Plugin.Firebase/blob/development/tests) you can find a MAUI project that lets you run integration tests. The default integration backend uses the Firebase Local Emulator Suite for Auth, Firestore, Functions, and Storage so most tests can run without a real Firebase project. You should definitely check out the ```*Fixture.cs``` files to learn how the plugin is supposed to work.

In case you would like to run the sample app or the real-Firebase integration backend by yourself, you need to add the `GoogleService-Info.plist` and `google-services.json` files of your own firebase project and adapt the other config files like `Info.plist, Entitlements.plist, AndroidManifest.xml`.

#### For windows users
@coop-tim has created a [.NET 8 sample project](https://github.com/coop-tim/maui-sample) with a really good and extensive description. It's targeting iOS and Android with Firebase Cloud Messaging, Analytics and the relevant build pipelines to get them built and pushed into App Center. Definitely worth checking it out!

## Using Firebase Local Emulator Suite
If you would like to use the [Firebase Local Emulator Suite](https://firebase.google.com/docs/emulator-suite) for your tests or rapid prototyping you can do so by following the steps of the [Getting started guide](https://firebase.google.com/docs/emulator-suite/connect_and_prototype) and calling the [`UseEmulator(host, port)`](https://github.com/TobiasBuchholz/Plugin.Firebase/blob/development/src/Firestore/Shared/IFirebaseFirestore.cs) method of the desired firebase service before doing any other operations.

For example the [`Plugin.Firebase.IntegrationTests`](https://github.com/TobiasBuchholz/Plugin.Firebase/tree/development/tests/Plugin.Firebase.IntegrationTests) project defaults to emulator-backed Auth, Firestore, Functions, and Storage tests. Its `DeviceRunners.Testing.Targets` reference makes the MAUI device app runnable with standard `dotnet test` commands and TRX output; `scripts/run-integration-emulators.sh` starts the Firebase emulators and seeds Auth around that run. The `integration-emulators-android` and `integration-emulators-ios` GitHub Actions checks run the same suites for pull requests. Use `SIMCTL_CHILD_PLUGIN_FIREBASE_TEST_BACKEND=real` for an iOS simulator or `PLUGIN_FIREBASE_TEST_BACKEND=real` for Android `dotnet test` to opt into a real Firebase project for products without local emulators. Launching the app directly opens the interactive visual runner.

## Troubleshooting
### Windows + Visual Studio + iOS long path issue
Visual Studio and Windows both have issues with long paths. The issue is explained (along with best-known workarounds) [here](https://github.com/AdamEssenmacher/GoogleApisForiOSComponents?tab=readme-ov-file#windows--visual-studio-long-path-issue).

### iOS: could not find a valid GoogleService-Info.plist
If startup fails with `` `FirebaseApp.configure()` could not find a valid GoogleService-Info.plist in your project ``, Firebase did not find a readable `GoogleService-Info.plist` at the root of the app bundle. The device log shows which case it is: `I-COR000012` means the file was not found, and `I-COR000011` means it was found but is not a valid plist dictionary. These lines may not appear in your IDE's output; look in Console.app (select the device or simulator), or for a simulator run `xcrun simctl spawn booted log stream`. A `BUNDLE_ID` mismatch does not cause this error; it is logged separately as `I-COR000008`.

The file in the bundle must be named exactly `GoogleService-Info.plist`, including case. A browser download renamed to `GoogleService-Info (1).plist`, or a casing difference, gives `I-COR000012` even when the file is at the bundle root. Don't rely on the simulator to catch a casing difference: the Mac's file system is usually case-insensitive, while a device's is case-sensitive.

Either of these setups embeds the file at the bundle root:
- Keep the file in the project root folder and include it with `<BundleResource Include="GoogleService-Info.plist" />`, as shown in [MAUI Project Configuration](#maui-project-configuration). Having the file in the folder is not enough on its own.
- Put the file in `Platforms/iOS/Resources/`. MAUI single projects include that folder as bundle resources automatically and drop the `Platforms/iOS/Resources/` prefix, so no `.csproj` entry is needed. If you move the file there, remove the root `<BundleResource>` entry: a leftover entry fails the build once the root file is gone, or triggers warning `MT7156` if a second copy remains.

A common mistake is keeping the file in `Platforms/iOS/` and adding `<BundleResource Include="Platforms/iOS/GoogleService-Info.plist" />`. That embeds it as `Platforms/iOS/GoogleService-Info.plist` inside the bundle, where Firebase does not look. Either move the file to one of the locations above, or set `LogicalName` so it is embedded at the root:

```xml
<BundleResource Include="Platforms/iOS/GoogleService-Info.plist" LogicalName="GoogleService-Info.plist" />
```

To check the result, build the app and look inside `bin/<Configuration>/net10.0-ios/<RuntimeIdentifier>/<AssemblyName>.app/`, for example `bin/Debug/net10.0-ios/iossimulator-arm64/MyApp.app/` for a simulator build (`ios-arm64` for a device build). `GoogleService-Info.plist`, with exactly that name, must be directly in that folder, not in a subfolder.

### iOS NativeAOT (`PublishAot`)
As of .NET 10 and the AdamE Firebase iOS bindings 12.x, Native AOT needs the trimmer to process the `Firebase.*` binding assemblies. While linking, the iOS SDK rewrites their block code (completion handlers and listeners) so it no longer needs the dynamic registrar, which Native AOT removes. `PublishAot` only takes effect when publishing (for example an archive for TestFlight), so Debug and plain `dotnet build` runs don't show the problem. See [#715](https://github.com/TobiasBuchholz/Plugin.Firebase/issues/715).

- Leave `MtouchLink` and `TrimMode` unset so the SDK links every assembly. An explicit `TrimMode`, even `full`, makes the SDK warn that all assemblies must be processed by the linker.
- Don't use `MtouchLink=SdkOnly`/`None`, `TrimMode=partial`, or a per-assembly `TrimMode=copy` on a `Firebase.*` assembly: these leave the binding assemblies unprocessed. Rooting them with `TrimmerRootAssembly` is fine.
- Symptoms of an unprocessed binding assembly: the build warns `MT2387: It's not safe to remove the dynamic registrar, because Firebase.<Name> references 'ObjCRuntime.BlockLiteral..ctor ...'`, and at runtime any call that passes a block throws `System.Diagnostics.UnreachableException` from `BlockLiteral.FindTrampoline`. That includes `SubscribeToTopicAsync` and listeners such as `AddAuthStateListener` and `AddSnapshotListener`, which apps often register at startup.
- Reflection-based code isn't trim-safe either: Firestore's model mapping is not currently compatible with full trimming or Native AOT (see the [Firestore docs](https://github.com/TobiasBuchholz/Plugin.Firebase/blob/development/docs/firestore.md)), and Functions `CallAsync<TResponse>` deserializes the response with reflection-based `System.Text.Json`.
- If you can't meet these requirements, remove `PublishAot`. iOS Release builds then default to Mono on .NET 10 and CoreCLR on .NET 11. On devices, both default to partial trimming (`SdkOnly`), which leaves the binding assemblies untrimmed and keeps the dynamic registrar available.

## Contributions

You are welcome to contribute to this project by creating a [Pull Request](https://docs.github.com/en/pull-requests/collaborating-with-pull-requests/proposing-changes-to-your-work-with-pull-requests/about-pull-requests). See `CONTRIBUTING.md` and `BUILDING.md` for contribution and build guidance. The project contains an .editorconfig file that handles the code formatting, so please apply the formatting rules by running `dotnet format Plugin.Firebase.sln` in the console before creating a Pull Request (see [dotnet-format docs](https://github.com/dotnet/format) or [this video](https://www.youtube.com/watch?v=lGvP9SZ98vM&t) for more information).

## License

`Plugin.Firebase` is released under the MIT license. See the [LICENSE](https://github.com/TobiasBuchholz/Plugin.Firebase/blob/development/LICENSE) file for details.
