# Remote Config

You can use Firebase Remote Config to define parameters in your app and update their values in the cloud, allowing you to modify the appearance and behavior of your app without distributing an app update.

## Installation
### Nuget
[![NuGet](https://img.shields.io/nuget/v/plugin.firebase.remote_config.svg?maxAge=86400&style=flat)](https://www.nuget.org/packages/Plugin.Firebase.RemoteConfig/)

> Install-Package Plugin.Firebase.RemoteConfig

## Setup

- Follow the instructions for the [basic setup](https://github.com/TobiasBuchholz/Plugin.Firebase/blob/master/README.md#basic-setup)
- Add a Remote Config key-value pair at your project in the [Firebase Console](https://console.firebase.google.com/)

## Usage

Take a look at the [documentation](https://github.com/AdamEssenmacher/GoogleApisForiOSComponents/blob/master/docs/Firebase/RemoteConfig/GettingStarted.md) for the AdamE.Firebase.iOS.RemoteConfig packages, because Plugin.Firebase's code is abstracted but still very similar.

Register a real-time update listener when you want Firebase to notify the app that published Remote Config values changed. The listener returns the changed keys; call `ActivateAsync()` explicitly when your app is ready to apply fetched values.

```csharp
var registration = CrossFirebaseRemoteConfig.Current.AddOnConfigUpdateListener(
    update => {
        if(update.UpdatedKeys.Contains("some_remote_config_key")) {
            _ = CrossFirebaseRemoteConfig.Current.ActivateAsync();
        }
    },
    error => {
        if(error is CrossPlatformFirebaseRemoteConfigException e) {
            Console.WriteLine($"{e.NativeErrorCode}: {e.NativeErrorMessage}");
        }
    });

registration.Dispose();
```

`onError` receives a `CrossPlatformFirebaseRemoteConfigException` (`Plugin.Firebase.Core.Exceptions`) for every error that the native SDK reports to the listener. It keeps the native exception as `InnerException` and passes the native metadata through. The codes are each SDK's own and differ between the platforms:

| Property | Android | iOS |
| --- | --- | --- |
| `NativeExceptionTypeName` | Java canonical class name, e.g. `com.google.firebase.remoteconfig.FirebaseRemoteConfigServerException` | `NSError` |
| `NativeErrorCode` | [`FirebaseRemoteConfigException.Code`](https://firebase.google.com/docs/reference/android/com/google/firebase/remoteconfig/FirebaseRemoteConfigException.Code) name, e.g. `CONFIG_UPDATE_NOT_FETCHED` | [`RemoteConfigUpdateError`](https://firebase.google.com/docs/reference/ios/firebaseremoteconfig/api/reference/Enums/FIRRemoteConfigUpdateError) name, e.g. `NotFetched`, or [`RemoteConfigError`](https://firebase.google.com/docs/reference/ios/firebaseremoteconfig/api/reference/Enums/FIRRemoteConfigError) name, e.g. `Throttled`, depending on the domain; otherwise the numeric code |
| `NativeErrorDomain` | `null` | `NSError` domain, e.g. `com.google.remoteconfig.update.ErrorDomain` or `com.google.remoteconfig.ErrorDomain` |
| `NativeErrorMessage` | The exception message | The `NSError` localized description |

After the backend announces an update, the native SDK fetches it. When that fetch fails, iOS passes the fetch error to `onError`, and Android doesn't call the listener.

Since code should be documenting itself you can also take a look at the following classes:
- [src/.../IFirebaseRemoteConfig.cs](https://github.com/TobiasBuchholz/Plugin.Firebase/blob/master/src/RemoteConfig/Shared/RemoteConfig/IFirebaseRemoteConfig.cs)
- [tests/.../RemoteConfigFixture.cs](https://github.com/TobiasBuchholz/Plugin.Firebase/blob/master/tests/Plugin.Firebase.IntegrationTests/RemoteConfig/RemoteConfigFixture.cs)

## Release notes
- Version 4.0.0
  - Add real-time Remote Config update listener
  - Using AdamE.Firebase.iOS.* minimum version 12.7.0
- Version 3.1.1
  - Using AdamE.Firebase.iOS.* minimum version 11
- Version 3.1.0
  - Update to .net8
- Version 3.0.0
  - Swapped Xamarin.Firebase.iOS.RemoteConfig (native SDK 8.10.0) for AdamE.Firebase.iOS.RemoteConfig (native SDK 10.24.0)
- Version 2.0.1
  - Remove unnecessary UseMaui property from csproj files
  - Readd net6.0 tfm
