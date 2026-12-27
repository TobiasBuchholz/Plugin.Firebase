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
var token = await CrossFirebaseInstallations.Current.GetTokenAsync();
var refreshedToken = await CrossFirebaseInstallations.Current.GetTokenAsync(forceRefresh: true);
```

## Token timing

Use `GetTokenResultAsync()` when you need timing information alongside the token. Like `GetTokenAsync()`, it accepts `forceRefresh: true` to request a fresh token.

```c#
var result = await CrossFirebaseInstallations.Current.GetTokenResultAsync();
```

| `IInstallationTokenResult` property | Android | iOS |
| --- | --- | --- |
| `Token` | Installation auth token | Installation auth token |
| `ExpirationDate` | `null` | Expiration as a `DateTimeOffset` |
| `TokenCreationTimestamp` | Creation time converted from Unix seconds to a `DateTimeOffset` | `null` |
| `TokenLifetime` | Full lifetime converted from seconds to a `TimeSpan` | `null` |

Android's `getTokenExpirationTimestamp()` reports the full lifetime starting at token creation. A cached token may have less time remaining. To calculate its expiration in your app, add `TokenLifetime` to `TokenCreationTimestamp`.

## Delete the current installation

`DeleteAsync()` deletes the current Firebase installation data from the client and Firebase backend. Firebase may create a new installation ID later if another Firebase service needs one.

```c#
await CrossFirebaseInstallations.Current.DeleteAsync();
```

Deleting an installation can affect Firebase services that identify app instances by Firebase installation ID, including Cloud Messaging, Remote Config, Analytics, A/B Testing, and In-App Messaging. Use it only for explicit user or test flows where resetting the installation is intended.

## Further reading
- [Manage Firebase installations](https://firebase.google.com/docs/projects/manage-installations)
- [Android FirebaseInstallations reference](https://firebase.google.com/docs/reference/android/com/google/firebase/installations/FirebaseInstallations)
- [Apple Installations reference](https://firebase.google.com/docs/reference/swift/firebaseinstallations/api/reference/Classes/Installations)