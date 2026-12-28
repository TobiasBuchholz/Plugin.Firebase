# Installations

Firebase Installations provides a stable app installation identifier, auth tokens for the installation, and a client API for deleting the current installation.

## Installation
### Nuget
[![NuGet](https://img.shields.io/nuget/v/plugin.firebase.installations.svg?maxAge=86400&style=flat)](https://www.nuget.org/packages/Plugin.Firebase.Installations/)

> Install-Package Plugin.Firebase.Installations

## Setup
- Follow the instructions for the [basic setup](https://github.com/TobiasBuchholz/Plugin.Firebase/blob/master/README.md#basic-setup).
- No service-specific initialization is required beyond `CrossFirebase.Initialize(...)`.

```c#
using Plugin.Firebase.Installations;

var installationId = await CrossFirebaseInstallations.Current.GetIdAsync();
var result = await CrossFirebaseInstallations.Current.GetTokenAsync(forceRefresh: false);
var token = result.Token;
```

## Token timing

`GetTokenAsync(forceRefresh)` returns an `IInstallationTokenResult` with the token and the timing information that the native SDK reports. The two SDKs report different values, and the plugin doesn't convert one into the other.

| Property | Android | iOS |
| --- | --- | --- |
| `Token` | Installation auth token | Installation auth token |
| `ExpirationDate` | `null` | Date when the token expires |
| `TokenLifetime` | Lifetime, counted from when the token was created | `null` |

On Android, the lifetime alone doesn't tell how long a cached token has left.

`ExpirationDate` and `TokenLifetime` are marked with `[SupportedOSPlatform]`, so the platform analyzer reports CA1416 where shared code reads them without a platform check:

```c#
if(OperatingSystem.IsIOS()) {
    Console.WriteLine($"Expires at {result.ExpirationDate}");
} else if(OperatingSystem.IsAndroid()) {
    Console.WriteLine($"Lifetime: {result.TokenLifetime}");
}
```

See the native references for [Android](https://firebase.google.com/docs/reference/android/com/google/firebase/installations/InstallationTokenResult) and [iOS](https://firebase.google.com/docs/reference/swift/firebaseinstallations/api/reference/Classes/InstallationsAuthTokenResult).

## Delete the current installation

`DeleteAsync()` deletes the current Firebase installation data from the client and Firebase backend. Firebase may create a new installation ID later if another Firebase service needs one.

```c#
await CrossFirebaseInstallations.Current.DeleteAsync();
```

Deleting an installation can affect Firebase services that identify app instances by Firebase installation ID, including Cloud Messaging, Remote Config, Analytics, A/B Testing, and In-App Messaging. Use it only for explicit user or test flows where resetting the installation is intended.

## Handling errors

`GetIdAsync()`, `GetTokenAsync()`, and `DeleteAsync()` wrap native failures in `CrossPlatformFirebaseInstallationsException`. On Android, that covers every Java exception that the native SDK throws or reports, not only Firebase ones. On iOS, it covers every `NSError` that the native SDK reports. The original exception is available as `InnerException`. Cancellation and managed exceptions propagate unchanged.

```c#
using Plugin.Firebase.Core.Exceptions;
using Plugin.Firebase.Installations;

try {
    var result = await CrossFirebaseInstallations.Current.GetTokenAsync(forceRefresh: true);
} catch(CrossPlatformFirebaseInstallationsException ex) {
    Console.WriteLine($"{ex.NativeExceptionTypeName} {ex.NativeErrorDomain} {ex.NativeErrorCode}");
    throw;
}
```

Shared error handlers can catch the base `CrossPlatformFirebaseException`. Use `NativeErrorCode` for diagnostics. The two SDKs define different codes.

- **Android** reports the Java class name and the Installations status name (for example, `UNAVAILABLE`). The domain is `null`, and the code is `null` when the exception has no status. For example, if the server rejects an installation ID during token refresh, the Android SDK reports a `Java.IO.IOException` without a status.
- **iOS** reports `NSError` and the original domain. Known codes in `com.firebase.installations` use the binding's `InstallationsErrorCode` name (for example, `ServerUnreachable`). Unknown codes and codes from other domains use the invariant numeric value.

## Further reading
- [Manage Firebase installations](https://firebase.google.com/docs/projects/manage-installations)
- [Android FirebaseInstallations reference](https://firebase.google.com/docs/reference/android/com/google/firebase/installations/FirebaseInstallations)
- [Apple Installations reference](https://firebase.google.com/docs/reference/swift/firebaseinstallations/api/reference/Classes/Installations)