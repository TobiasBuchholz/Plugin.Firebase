# Auth

You can use [Firebase Authentication](https://firebase.google.com/docs/auth) to allow users to sign in to your app using one or more sign-in methods, including email address and password sign-in, and federated identity providers such as Google Sign-in and Facebook Login.

## Installation
### Nuget
[![NuGet](https://img.shields.io/nuget/v/plugin.firebase.auth.svg?maxAge=86400&style=flat)](https://www.nuget.org/packages/Plugin.Firebase.Auth/)

> Install-Package Plugin.Firebase.Auth

## Setup

- Follow the instructions for the [basic setup](https://github.com/TobiasBuchholz/Plugin.Firebase/blob/master/README.md#basic-setup)
- Enable Authentication at your project in the [Firebase Console](https://console.firebase.google.com/).
- For Google or Facebook sign-in, follow the [native credential instructions for your Auth version](#native-provider-credentials). The discontinued v3 packages `Plugin.Firebase.Auth.Google` and `Plugin.Firebase.Auth.Facebook` are incompatible with `Plugin.Firebase.Auth` 5.0 and later.

### iOS specifics
- Enable keychain entitlement in Entitlements.plist:

```xml
  <dict>
    <key>keychain-access-groups</key>
    <array>
      <string>$(AppIdentifierPrefix)my.fancy.app</string>
    </array>
  </dict>
```
- For [Google Sign-In](https://firebase.google.com/docs/auth/ios/google-signin), add a URL scheme to your app's `Info.plist`. Replace the example value with `REVERSED_CLIENT_ID` from `GoogleService-Info.plist`.
```xml
  <key>CFBundleURLTypes</key>
  <array>
    <dict>
      <key>CFBundleURLSchemes</key>
      <array>
        <string>com.googleusercontent.apps.123456-abcdef</string>
      </array>
    </dict>
  </array>
```
- For more specific instructions take a look at the official [Firebase documentation](https://firebase.google.com/docs/auth/ios/start?hl=en)

### Android specifics

- Make sure you have added the SHA-1 fingerprint matching the keystore you've used for signing the app bundle to the android project settings in the firebase console: 

![SHA-1 certificate fingerprints in the Android app settings in Firebase Console](https://raw.githubusercontent.com/TobiasBuchholz/Plugin.Firebase/58f3b92cfb580ce3a7536619e202bffafc113abc/art/project_settings_sha1.png)

- On Android, .NET MAUI 11 resolves `Xamarin.AndroidX.Credentials` 1.6.x, while `Xamarin.Firebase.Auth` 123.0.0 pulls in the 1.2.x Play Services provider. To avoid `NU1608`, reference a provider version that matches the Credentials version in your app. For example, with Credentials 1.6.0.1, add this to your `.csproj`:

```xml
<ItemGroup Condition="$([MSBuild]::GetTargetPlatformIdentifier('$(TargetFramework)')) == 'android'">
  <PackageReference Include="Xamarin.AndroidX.Credentials.PlayServicesAuth" Version="1.6.0.1" />
</ItemGroup>
```

For more specific instructions take a look at the official [Firebase documentation](https://firebase.google.com/docs/auth/android/start?hl=en)

## Usage

Take a look at the [documentation](https://github.com/AdamEssenmacher/GoogleApisForiOSComponents/blob/master/docs/Firebase/Auth/GettingStarted.md) for the AdamE.Firebase.iOS.Auth packages, because Plugin.Firebase's code is abstracted but still very similar.

Since code should be documenting itself you can also take a look at the following classes:
- [src/.../IFirebaseAuth.cs](https://github.com/TobiasBuchholz/Plugin.Firebase/blob/master/src/Auth/Shared/IFirebaseAuth.cs)
- [src/.../IFirebaseUser.cs](https://github.com/TobiasBuchholz/Plugin.Firebase/blob/master/src/Auth/Shared/IFirebaseUser.cs)
- [tests/.../AuthFixture.cs](https://github.com/TobiasBuchholz/Plugin.Firebase/blob/master/tests/Plugin.Firebase.IntegrationTests/Auth/AuthFixture.cs)
- [sample/.../AuthService.cs](https://github.com/TobiasBuchholz/Plugin.Firebase/blob/master/sample/Playground/Common/Services/Auth/AuthService.cs)

### Email-link sign-in

Set `ActionCodeSettings.HandleCodeInApp` to `true` before calling `SendSignInLink`. Call `SignInWithEmailLinkAsync` only if `IsSignInWithEmailLink(link)` returns true. On iOS, violating either precondition terminates the app during [sending](https://github.com/firebase/firebase-ios-sdk/blob/12.19.3/FirebaseAuth/Sources/Swift/Auth/Auth.swift#L1224-L1227) or [sign-in](https://github.com/firebase/firebase-ios-sdk/blob/12.19.3/FirebaseAuth/Sources/Swift/Auth/Auth.swift#L2195-L2205). On Android the task faults with `Java.Lang.IllegalArgumentException`, which the plugin does not wrap.

### Reading integer claims

For token expiry, use `result.ExpirationDate` on both platforms. In Auth 5.0.1, `GetClaim<long>` can throw `InvalidCastException` for a small integer on Android. Reading `Claims` can also throw `ArgumentException` for nested objects.

In the **next Auth release**, use `GetClaim<long>` for signed integer claims instead of casting a boxed value. Android boxes small integers as `int` and larger ones within the signed 64-bit range as `long`. iOS typically boxes both as `long`. The same difference applies to `object` elements and values in collections returned by `GetClaim<T>`. For an existing boxed integer in range, use `Convert.ToInt64`.

### Native provider credentials

Obtain a `Firebase.Auth.AuthCredential` in platform-specific code using the [provider SDK](https://firebase.google.com/docs/auth).

**Plugin.Firebase.Auth 5.0.1 and earlier** — Use the native default Auth instance (`Firebase.Auth.FirebaseAuth.Instance` on Android or `Firebase.Auth.Auth.DefaultInstance` on iOS) to sign in. To link a credential, use that instance’s current user. The plugin reads the same auth state through `CrossFirebaseAuth.Current.CurrentUser`.

**Next Auth release** — The Android and iOS versions of `IFirebaseAuth` add `SignInWithCredentialAsync` and `LinkWithCredentialAsync`. Use these methods in platform-specific code for the plugin’s exception handling and user conversion.

```csharp
using Plugin.Firebase.Auth;

#if ANDROID
var credential = Firebase.Auth.EmailAuthProvider.GetCredential(email, password);
#elif IOS
var credential = Firebase.Auth.EmailAuthProvider.GetCredentialFromPassword(email, password);
#endif

var user = await CrossFirebaseAuth.Current.SignInWithCredentialAsync(credential);
```

Use `LinkWithCredentialAsync(credential)` the same way when linking a provider credential to the current user.

### Updating profile data

Auth 5.0.1 exposes `UpdateProfileAsync(displayName, photoUrl)`. The **next Auth release** adds `UserProfileChangeRequest.Builder` to select which fields to update. Fields omitted from the request remain unchanged, and `""` is passed through to Firebase as an explicit value.

```csharp
await CrossFirebaseAuth.Current.CurrentUser.UpdateProfileAsync(
    new UserProfileChangeRequest.Builder()
        .SetDisplayName("Bruce Wayne")
        .SetPhotoUrl("https://example.com/bruce.jpg")
        .Build()
);
```

The string overload treats `""` as omitted and becomes obsolete in the next release.

With either method, including the string overload in Auth 5.0.1, `null` removes the display name or photo URL from the account on Android. On iOS it only clears the value on the local user. The native SDK [leaves it out of the request](https://github.com/firebase/firebase-ios-sdk/blob/12.19.3/FirebaseAuth/Sources/Swift/Backend/RPC/SetAccountInfoRequest.swift#L143-L157), so the previous value returns when the user is reloaded, for example by `ReloadCurrentUserAsync` in Auth 5.0.1 or `ReloadAsync` in the next release.

### Phone number verification

On iOS, sign-in and linking use the last verification ID stored after a successful call. A failed call keeps the previous ID. Overlapping calls update the ID in completion order, even for different numbers. Await each verification before starting another. Call `VerifyPhoneNumberAsync` while the app has a visible window. Auth 5.0.1 throws `InvalidOperationException` without one. In the **next Auth release**, the task stays pending if a reCAPTCHA challenge is needed and there is no window, [as in the native SDK](https://github.com/firebase/firebase-ios-sdk/blob/12.19.3/FirebaseAuth/Sources/Swift/Utilities/AuthDefaultUIDelegate.swift#L75-L78).

Await `VerifyPhoneNumberAsync(phoneNumber)` before calling `SignInWithPhoneNumberVerificationCodeAsync(code)` or `LinkWithPhoneNumberVerificationCodeAsync(code)`. In Auth 5.0.1 on Android the task returns before the SMS callback. The example and Android behavior below describe the **next Auth release**, where the task waits for verification and faults with `CrossPlatformFirebaseAuthException` when verification fails, for example for an invalid phone number or when the SMS quota is exceeded.

```csharp
await CrossFirebaseAuth.Current.VerifyPhoneNumberAsync("+15555550100");
// ask the user for the code from the SMS
var user = await CrossFirebaseAuth.Current.SignInWithPhoneNumberVerificationCodeAsync(code);
```

Android differs from iOS in these ways:
- A repeat call for a phone number that already received a code sends a new code: the plugin passes the native resend token (`ForceResendingToken`), so Firebase starts a new verification, as a "Resend" button expects. Until the new code is sent, sign-in keeps using the previous code, also if the new verification fails or times out.
- A call for the same number while the previous call is still pending returns that call's task.
- A call for a different phone number cancels the task of an earlier call that is still pending. Sign-in then uses only the new number's verification.
- Before it sends the code, the native SDK runs app verification, which can show a reCAPTCHA challenge in a browser tab. The native SDK can drop the callbacks if the activity stops before the code is sent, for example when the user switches to another app. If the native SDK reports no sent code, completion or failure within five minutes of the call, the task faults with `TimeoutException`; call `VerifyPhoneNumberAsync` again. Apply a shorter timeout of your own if your UI needs one.
- The task also completes if Firebase verifies the number without sending a code. In firebase-auth 23.x that only happens for test numbers set up with the native `FirebaseAuthSettings.setAutoRetrievedSmsCodeForPhoneNumber` setting, which the plugin doesn't wrap; in production a code is always sent. Sign-in and link then use that credential and ignore their code argument until the next `VerifyPhoneNumberAsync` call. When Android retrieves the SMS automatically after sending a code, the code you pass is still used.
- The native callbacks arrive on the main thread. Don't block on the task with `Wait()` or `Result` from the UI thread, which deadlocks; await it instead.

## Language

Set `LanguageCode = "fr"` (or any BCP-47 code) before invoking an Auth flow that triggers user-facing content such as password-reset emails, email-verification emails, or phone-auth SMS.
Call `UseAppLanguage()` to reset to the app language.

## User reauthentication and reload

In Auth 5.0.1, use `CrossFirebaseAuth.Current.ReloadCurrentUserAsync()` to refresh the current user. Reauthenticate through the native SDK.

The **next Auth release** adds two methods to `IFirebaseUser`. Call `CurrentUser.ReauthenticateWithEmailAndPasswordAsync(email, password)` before sensitive email/password user operations that require recent authentication.
Call `CurrentUser.ReloadAsync()` to refresh that user from the backend. This is the preferred thin-wrapper API because Firebase exposes reload on the user object.

For example, after sending an email-verification message, reload the user before reading `IsEmailVerified` again:

```csharp
var user = CrossFirebaseAuth.Current.CurrentUser;
if(user is not null) {
    await user.ReloadAsync();
    var isVerified = user.IsEmailVerified;
}
```

`ReloadCurrentUserAsync()` becomes obsolete in that release.

## Error handling

Check for empty email and password inputs before calling Auth. Android rejects them before making a request with `Java.Lang.IllegalArgumentException`, which bypasses the plugin's exception handler. In the next release, `ReauthenticateWithEmailAndPasswordAsync` can throw during the call itself, before returning a task.

Native Firebase Auth failures are wrapped in `CrossPlatformFirebaseAuthException`. The wrapper preserves the original native exception in `InnerException` and exposes stable inspection fields for the native exception type, domain, code, and message.

`FirebaseAuthErrorClassifier.TryClassify(...)` is an optional, best-effort helper for common failures such as invalid credentials, missing users, user collisions, weak passwords, recent-login requirements, and throttling. Call it explicitly in your app code when you want a simple cross-platform branch. When classification returns `null`, fall back to `NativeExceptionTypeName`, `NativeErrorDomain`, `NativeErrorCode`, `NativeErrorMessage`, or `InnerException`.

The example uses the **next release** sign-in method. On Auth 5.0.1, pass `createsUserAutomatically: false` as the third argument to avoid creating an account after a failed sign-in.

```csharp
public async Task<string?> SignInAsync(string email, string password)
{
    if(string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password)) {
        return "Enter an email address and password.";
    }

    try {
        await CrossFirebaseAuth.Current.SignInWithEmailAndPasswordAsync(email, password);
        return null;
    } catch(CrossPlatformFirebaseAuthException ex) {
        return FirebaseAuthErrorClassifier.TryClassify(ex) switch {
            FirebaseAuthFailure.InvalidCredentials => "Invalid email or password.",
            FirebaseAuthFailure.UserNotFound => "No account exists for that email address.",
            FirebaseAuthFailure.TooManyRequests => "Too many attempts. Try again later.",
            _ => ex.NativeErrorMessage
        };
    }
}
```

## Migration from v4

Before v5, Auth failures were typically handled by catching `FirebaseAuthException` and inspecting its normalized `Reason` value.

In v5:
- Catch `CrossPlatformFirebaseAuthException`.
- Call `FirebaseAuthErrorClassifier.TryClassify(ex)` only if you want a simple cross-platform classification.
- Inspect `NativeExceptionTypeName`, `NativeErrorDomain`, `NativeErrorCode`, `NativeErrorMessage`, or `InnerException` when you need precise native details.
- `SignOutAsync()` now follows the same unified exception model when the underlying native Auth SDK reports a failure.

## Next-release migration notes

`SignInWithEmailAndPasswordAsync(email, password)` no longer has a `createsUserAutomatically` parameter, and it no longer creates an account when sign-in fails. It only signs in, like the native call, and throws the native sign-in error (#764).

- Calls that pass `createsUserAutomatically` no longer compile. Remove the argument.
- If your app relied on automatic creation, add an explicit sign-up action and call `CreateUserAsync` from that action.
  Handle sign-in failures in the sign-in flow so the user sees the original error.

In the sign-in action:

```csharp
await CrossFirebaseAuth.Current.SignInWithEmailAndPasswordAsync(email, password);
```

In the sign-up action, after the user chooses to create an account:

```csharp
await CrossFirebaseAuth.Current.CreateUserAsync(email, password);
```

### Android phone verification

On Android, `VerifyPhoneNumberAsync` now completes once the verification code has been sent, as on iOS. Previously it completed right after starting native verification. This changes behavior in these ways:

- Verification failures, such as an invalid phone number or an exceeded SMS quota, fault the task with `CrossPlatformFirebaseAuthException`. Previously they were dropped, and the next sign-in or link call failed or used an old verification ID.
- If the native SDK reports no sent code, completion or failure within five minutes, for example because it dropped the callbacks when the activity stopped, the task faults with `TimeoutException`.
- Code that blocks on the task from the UI thread, with `Wait()` or `Result`, now deadlocks because Android delivers the callbacks on the main thread. Await the task instead.
- A repeat call for a number that already received a code now sends a new code, using the native resend token. Previously the native SDK could reuse its session for that number and send nothing. A call for the same number while the previous call is still pending returns that call's task, and a call for a different number cancels a still-pending earlier task.
- A verification completed without a code, which in firebase-auth 23.x only happens for natively configured test numbers, completes the task, and sign-in or link uses that credential. Previously that credential was ignored.

### iOS phone verification

On iOS, `VerifyPhoneNumberAsync` no longer needs a window when it starts. Auth 5.0.1 threw `InvalidOperationException` at the start if the app had no active window. Now a window is only needed if the native SDK shows a reCAPTCHA challenge, and without one the task stays pending. If you relied on that exception, check for a visible window before the call.

### Typed claim reads

In Auth 5.0.1, reading an object-valued claim threw `ArgumentException` on both platforms. This also affected `Claims` because ID tokens include a nested `firebase` object. After upgrading, `Claims` and `GetClaim<T>` can return nested objects as dictionaries and arrays as lists. See [Reading integer claims](#reading-integer-claims) for the types of boxed numbers.

`IAuthTokenResult.GetClaim<T>` now converts numeric claims to the requested type, with the same rules on both platforms:

- A numeric claim can be read as any numeric type (including `decimal`), an enum, or a nullable form of either. Previously Android threw `InvalidCastException` unless `T` was exactly the type the native SDK parsed the claim into, so `GetClaim<long>` failed for a small value. iOS returned `null` for `decimal`, so the call threw `NullReferenceException`.
- A value outside the range of `T` throws `OverflowException`. Previously iOS wrapped it: a claim of 300 read as `byte`, or as a `byte`-backed enum, became 44. Enums are range checked against their underlying type, not against their defined members.
- A fractional value read as an integral type or an enum truncates toward zero, so 2.7 becomes 2 and -2.7 becomes -2. The range check uses the value before truncation, so 2147483647.9 read as `int` or -0.5 read as `uint` throws `OverflowException`. NaN and infinity throw `OverflowException` when read as an integral type, an enum, or `decimal`. A value that would round to infinity when read as `float` throws `OverflowException`.
- Claims are not coerced between JSON types. A string or boolean claim read as a number, a numeric or boolean claim read as `string`, a numeric claim read as `bool`, and any claim read as `char` throw `InvalidCastException`. Android already threw in these cases. iOS used to return 1 or 0 for a boolean read as a number, whether a number was non-zero for a number read as `bool`, `null` for a number or boolean read as `string`, and a character made from the low byte of a number read as `char`.
- The same conversion rules apply to list elements and dictionary values. For example, a number in a `List<long>` converts to `long`. Reading it as a `string` or `bool` throws `InvalidCastException`. An object or array read into an incompatible type, such as a nested object in a `Dictionary<string, string>`, also throws `InvalidCastException`.
- A `double` claim value read as `decimal` is converted from its shortest round-trip text, which has up to 17 significant digits. A `decimal` has at most 28 decimal places, so a small value can lose significant digits or become zero. For example, 1.2345678901234568e-22 becomes 1.234568e-22, and 1e-30 becomes 0.
- On iOS, a typed numeric read of an `NSDecimalNumber` uses the digits the native JSON parser stored. For example, -9223372036854775809 read as `long` throws `OverflowException`, and 9223372036854775806.9 read as `long` returns 9223372036854775806.
  - Read as `float` or `double`, the value is correctly rounded from its stored digits. Read as `decimal`, it is range checked and then rounded to the 28 or 29 significant digits and at most 28 decimal places a `decimal` holds. So 79228162514264337593543950335.1 throws `OverflowException`, and a small value can lose digits or become zero, as above.
  - Digits the parser has already rounded away can't be recovered. For example, it parses 1.0000000000000001 as 1, and 255.00000000000000000000000000000000000000000001 as 255, which then fits a `byte`.
  - Android parses such numbers as `double`, so there they keep only `double` precision, and the same claim can convert differently on the two platforms. On iOS, `Claims` and `GetClaim<object>` return these decimal numbers as `double`, with the same rounding as `GetClaim<double>`.

A JSON `null` inside a list or object claim is kept as `null` when the requested element or value type can hold it, such as `List<long?>`, `List<string>` or `Dictionary<string, object>`. Read into a non-nullable value type, such as `List<long>` or `Dictionary<string, bool>`, it throws `ArgumentNullException`. Previously, on iOS, a `null` inside a list claim threw `NullReferenceException` for every element type (#777).

On iOS, read each claim as its JSON type and convert it in your own code if you relied on the old coercions.

`GetClaim<T>` throws `KeyNotFoundException` on both platforms when the token has no claim with the requested key. Previously iOS threw `NullReferenceException` (#778). Android already threw `KeyNotFoundException`. If you caught `NullReferenceException` for a missing claim on iOS, catch `KeyNotFoundException` instead, or check `Claims.ContainsKey(key)` first.

### Custom interface implementations

Projects that implement or mock the Auth interfaces need these changes to compile:

- `IFirebaseUser`: add `ReauthenticateWithEmailAndPasswordAsync(string email, string password)`, `ReloadAsync()` and `UpdateProfileAsync(UserProfileChangeRequest request)`.
- `IFirebaseAuth`: remove the `createsUserAutomatically` parameter from `SignInWithEmailAndPasswordAsync`.

Rebuild existing implementations against the new version; older binaries can fail to load with `TypeLoadException`.

## Release notes
- Next
  - **Breaking:** Remove the `createsUserAutomatically` parameter from `SignInWithEmailAndPasswordAsync`. It now only signs in; call `CreateUserAsync` to create accounts (#764).
  - Add email/password user reauthentication and user-level reload APIs. Custom `IFirebaseUser` implementations must add both methods; see the migration notes above.
  - Add `IFirebaseUser.UpdateProfileAsync(UserProfileChangeRequest)`, which tells omitted, `null` and `""` values apart, and mark the string overload obsolete. Custom `IFirebaseUser` implementations must add it.
  - Mark `ReloadCurrentUserAsync()` obsolete; use `CurrentUser.ReloadAsync()` after checking `CurrentUser` is not `null`.
  - Android: `VerifyPhoneNumberAsync` completes when the code is sent and faults on verification failure, or with `TimeoutException` if the native SDK reports nothing within five minutes. A repeat call for the same number sends a new code. See the migration notes above.
  - `GetClaim<T>` converts numeric claims to any requested numeric or enum type on both platforms, truncates fractional values toward zero, throws `OverflowException` for out-of-range values, and throws `InvalidCastException` instead of coercing claims between JSON types (issues #709, #710).
  - `Claims` and `GetClaim<T>` support nested dictionaries and lists. Reading object-valued claims threw `ArgumentException` on both platforms in 5.0.1 (#607).
  - iOS: `GetClaim<T>` throws `KeyNotFoundException` for a missing claim, as on Android, instead of `NullReferenceException` (#778).
  - iOS: a JSON `null` inside a list claim is kept, or throws `ArgumentNullException` for a non-nullable element type, instead of always throwing `NullReferenceException` (#777).
  - Set `CrossPlatformFirebaseAuthException.NativeErrorCode` on Android in trimmed (Release) builds, where it was always `null`.
  - Add `net11.0`, `net11.0-android` and `net11.0-ios` target frameworks alongside `net10.0`. .NET MAUI 11 Android apps need an explicit `Xamarin.AndroidX.Credentials.PlayServicesAuth` reference; see [Android specifics](#android-specifics).
- Version 5.0.1
  - Fix for wrong Core project version dependency at nuget.org
- Version 5.0.0
  - Replace the normalized `FirebaseAuthException` / `FIRAuthError` model with `CrossPlatformFirebaseAuthException`.
  - Preserve native Firebase Auth exceptions in `InnerException` and expose platform-specific metadata for inspection.
  - Add `FirebaseAuthErrorClassifier` for best-effort, non-exhaustive classification of common Auth failures.
  - Migrate by catching `CrossPlatformFirebaseAuthException`, optionally calling `FirebaseAuthErrorClassifier.TryClassify(ex)`, and using native metadata for precise handling.
- Version 4.0.1
  - Add `ReloadCurrentUserAsync()` to refresh the currently signed in user from the backend.
  - Add `LanguageCode` and `UseAppLanguage()` to control the language used for Auth-generated user-facing flows (reset/verification emails, SMS).
- Version 4.0.0
  - Upgrade baseline to **.NET 9+**.
  - Remove MAUI-specific dependencies (Auth remains usable from non-MAUI mobile .NET projects).
    - Android initialization now requires an `ActivityLocator` function (e.g. `() => Platform.CurrentActivity`).
  - Raise minimum platform versions (iOS 15+, Android 23+).
  - Raise minimum Firebase SDK versions (iOS 12.5+, Android BoM 33.0+).
  - Remove built-in Auth provider implementations (Facebook/Google/Apple); providers must be implemented directly via native SDKs per platform.
- Version 3.1.2
  - Fix NRE with Google Auth when cancelling sign in (#500)
- Version 3.1.1
  - Using AdamE.Firebase.iOS.* minimum version 11
- Version 3.1.0
  - Update to .net8
- Version 3.0.0
  - Swapped Xamarin.Firebase.iOS.Auth (native SDK 8.10.0) for AdamE.Firebase.iOS.Auth (native SDK 10.24.0)
- Version 2.0.7
  - Added AddAuthStateListener to FirebaseAuth (PR #246)
- Version 2.0.6
  - Fix dates in android AuthTokenResultWrapper (issue #244)
- Version 2.0.5
  - Bump up Xamarin.Firebase.Auth from 121.0.8 to 122.2.0 (issue #131)
- Version 2.0.4
  - Separating Auth.Google into its own package (PR #210)
- Version 2.0.3
  - Return `FirebaseUser` in `FirebaseAuthImplementation.CreateUserAsync(email, password)` method (issue #183)
- Version 2.0.2
  - Bump up Xamarin.Google.iOS.SignIn from 5.0.2.3 to 5.0.2.4 (issue #158)
- Version 2.0.1
  - Remove unnecessary UseMaui property from csproj files
  - Readd net6.0 tfm
