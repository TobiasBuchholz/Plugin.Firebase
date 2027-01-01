# Auth

You can use [Firebase Authentication](https://firebase.google.com/docs/auth) to allow users to sign in to your app using one or more sign-in methods, including email address and password sign-in, and federated identity providers such as Google Sign-in and Facebook Login.

## Installation
### Nuget
[![NuGet](https://img.shields.io/nuget/v/plugin.firebase.auth.svg?maxAge=86400&style=flat)](https://www.nuget.org/packages/Plugin.Firebase.Auth/)

> Install-Package Plugin.Firebase.Auth

## Setup

- Follow the instructions for the [basic setup](https://github.com/TobiasBuchholz/Plugin.Firebase/blob/master/README.md#basic-setup)
- Enable Authentication at your project in the [Firebase Console](https://console.firebase.google.com/).
- For Google or Facebook sign-in, follow the [native credential instructions](#native-provider-credentials). The discontinued v3 packages `Plugin.Firebase.Auth.Google` and `Plugin.Firebase.Auth.Facebook` are incompatible with `Plugin.Firebase.Auth` 5.0 and later.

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

![firestore_poco.png](../art/project_settings_sha1.png)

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

### Sign-in results

The sign-in members, `CreateUserAsync`, `LinkWithCredentialAsync` and `ReauthenticateAsync` return an `AuthResult`, like the native [`AuthResult`](https://firebase.google.com/docs/reference/android/com/google/firebase/auth/AuthResult) on Android and [`AuthDataResult`](https://firebase.google.com/docs/reference/swift/firebaseauth/api/reference/Classes/AuthDataResult) on iOS.

```csharp
var result = await CrossFirebaseAuth.Current.SignInAnonymouslyAsync();
var user = result.User;
var isNewUser = result.AdditionalUserInfo?.IsNewUser;
```

The platforms differ in these ways:
- `User` is nullable because the Android SDK declares it so. On iOS it is never `null`.
- `AdditionalUserInfo` is `null` on iOS after linking an email or phone credential, and after an anonymous sign-in that returns the anonymous user who is already signed in.
- `AdditionalUserInfo.ProviderId` is `null` on Android when there is no data from an identity provider, for example after a sign-in with an email address and password. iOS returns the ID of the sign-in provider, such as `password`, and an empty string after an anonymous or custom token sign-in.
- The values in `AdditionalUserInfo.Profile` are converted like `IAuthTokenResult.Claims`. The .NET type of a number depends on the platform.

### Credentials

Signing in, linking and reauthenticating with a credential takes two steps, as in the native SDKs: create the credential, then pass it to `SignInWithCredentialAsync` on `IFirebaseAuth`, or to `LinkWithCredentialAsync` or `ReauthenticateAsync` on `IFirebaseUser`. `UpdatePhoneNumberAsync` takes a phone credential, and throws `ArgumentException` for one of another provider.

```csharp
var credential = EmailAuthProvider.GetCredential(email, password);

// link the signed in user, for example an anonymous one
await CrossFirebaseAuth.Current.CurrentUser!.LinkWithCredentialAsync(credential);
```

| Factory | Native call on Android | Native call on iOS |
|---|---|---|
| `EmailAuthProvider.GetCredential(email, password)` | `getCredential` | `credential(withEmail:password:)` |
| `EmailAuthProvider.GetCredentialWithLink(email, link)` | `getCredentialWithLink` | `credential(withEmail:link:)` |
| `PhoneAuthProvider.GetCredential(verificationId, verificationCode)` | `getCredential` | `credential(withVerificationID:verificationCode:)` |

The platforms differ in these ways:
- Android rejects an empty argument when the credential is created, with `CrossPlatformFirebaseAuthException`. iOS accepts it, and the call that uses the credential fails.
- Android also rejects a link that isn't an email sign-in link when the credential is created. iOS accepts it, and the native SDK then terminates the app when the credential is used. Check the link with `IsSignInWithEmailLink(link)` first.
- `AuthCredential.SignInMethod` is available on Android only, and `null` on iOS.

### Native provider credentials

For other providers, such as Google, Facebook and Apple, obtain a native `Firebase.Auth.AuthCredential` in platform-specific code using the [provider SDK](https://firebase.google.com/docs/auth). `ToAbstract()` wraps it in the shared `AuthCredential`, and `ToNative()` returns the native one.

```csharp
#if ANDROID
using Plugin.Firebase.Auth.Platforms.Android.Extensions;
#elif IOS
using Plugin.Firebase.Auth.Platforms.iOS.Extensions;
#endif

var result = await CrossFirebaseAuth.Current.SignInWithCredentialAsync(nativeCredential.ToAbstract());
```

`AuthCredential`, `EmailAuthProvider` and `PhoneAuthProvider`, and on iOS `AdditionalUserInfo`, exist in both the `Plugin.Firebase.Auth` and the native `Firebase.Auth` namespace. A file that imports both needs an alias, such as `using NativeAuthCredential = Firebase.Auth.AuthCredential;`.

### Updating profile data

Use `UserProfileChangeRequest.Builder` when updating profile fields. Fields omitted from the request remain unchanged, `null` clears a field, and `""` is passed through to Firebase as an explicit value.

```csharp
await CrossFirebaseAuth.Current.CurrentUser.UpdateProfileAsync(
    new UserProfileChangeRequest.Builder()
        .SetDisplayName("Bruce Wayne")
        .SetPhotoUrl(null)
        .Build()
);
```

The legacy `UpdateProfileAsync(string? displayName = "", string? photoUrl = "")` overload treats `""` as omitted and is obsolete.

### Phone number verification

`VerifyPhoneNumberAsync(phoneNumber)` completes when the verification code has been sent, and returns the verification ID. Create a [credential](#credentials) from the ID and the code, and sign in with it, link it or update the phone number with it. The task faults with `CrossPlatformFirebaseAuthException` when verification fails, for example for an invalid phone number or when the SMS quota is exceeded.

```csharp
var result = await CrossFirebaseAuth.Current.VerifyPhoneNumberAsync("+15555550100");
// ask the user for the code from the SMS
var credential = PhoneAuthProvider.GetCredential(result.VerificationId!, code);
var authResult = await CrossFirebaseAuth.Current.SignInWithCredentialAsync(credential);
```

Android differs from iOS in these ways:
- Every call reaches the native [`PhoneAuthProvider`](https://firebase.google.com/docs/reference/android/com/google/firebase/auth/PhoneAuthProvider) with a timeout of 60 seconds, or the one you pass to the [Android overload](#timeout-and-resending-a-code). Until the number's verification completes, fails or times out, a repeat call sends no new SMS and gets that verification's task, pending or completed, with the earlier ID. This also holds after a sign-in has used the ID, and Firebase rejects a used ID as invalid.
- Firebase can report nothing at all, for example if the activity stops before the code is sent. The task then faults with `TimeoutException` when the timeout has elapsed since the call that started the verification. That time includes app verification, such as a reCAPTCHA challenge. After a missed answer Firebase accepts no new request for the number for about 120 seconds, and calls in that time fault with `TimeoutException` too.
- Android can create the credential itself, see [Credentials that Android retrieves](#credentials-that-android-retrieves).
- The native callbacks arrive on the main thread, and the plugin starts the native verification there too. A call from another thread returns its task right away and the verification starts once the main thread is free, with the activity that is current then. Don't block the UI thread on the task with `Wait()` or `Result`, which deadlocks; await it instead.

#### Credentials that Android retrieves

`RetrievedCredential` on the result is a task for a credential that Android creates without the user's input. It is `null` on iOS. On Android there are two cases:
- Google Play services reads the SMS after the code was sent. The task completes with the credential then, or with `null` when the verification ends without one.
- Firebase verifies the number without sending a code. `VerificationId` is then `null`, and the task has already completed with the credential. In firebase-auth 23.x that only happens for test numbers set up with the native `FirebaseAuthSettings.setAutoRetrievedSmsCodeForPhoneNumber` setting, which the plugin doesn't wrap.

```csharp
if(OperatingSystem.IsAndroid() && await result.RetrievedCredential! is { } credential) {
    await CrossFirebaseAuth.Current.SignInWithCredentialAsync(credential);
}
```

#### Timeout and resending a code

iOS starts a new request on every `VerifyPhoneNumberAsync` call. On Android, Firebase needs the resend token it delivered with the code. An overload for Android takes the timeout and that token, as the native [`PhoneAuthOptions`](https://firebase.google.com/docs/reference/android/com/google/firebase/auth/PhoneAuthOptions.Builder) does. On iOS it throws `NotSupportedException`.

```csharp
var auth = CrossFirebaseAuth.Current;
var result = await auth.VerifyPhoneNumberAsync(phoneNumber);

// later, when the user asks for a new code
result = OperatingSystem.IsAndroid()
    ? await auth.VerifyPhoneNumberAsync(phoneNumber, TimeSpan.FromSeconds(60), result.ResendToken)
    : await auth.VerifyPhoneNumberAsync(phoneNumber);
```

- A call with a token starts a new verification and cancels the task of an earlier call for the number that is still pending.
- A call without a token gets the task of the number's current verification, also if its timeout is different. The timeout of the call that started the verification still applies.
- A timeout of 0 turns off SMS retrieval. A task without an answer then faults with `TimeoutException` after 60 seconds.

## Language

Set `LanguageCode = "fr"` (or any BCP-47 code) before invoking an Auth flow that triggers user-facing content such as password-reset emails, email-verification emails, or phone-auth SMS.
Call `UseAppLanguage()` to reset to the app language.

## User reauthentication and reload

Call `CurrentUser.ReauthenticateAsync(credential)` before sensitive user operations that require recent authentication. It takes a [credential](#credentials) of any provider and fails if the credential belongs to a different user.

```csharp
var credential = EmailAuthProvider.GetCredential(email, password);
await CrossFirebaseAuth.Current.CurrentUser!.ReauthenticateAsync(credential);
```

Call `CurrentUser.ReloadAsync()` to refresh that user from the backend.

For example, after sending an email-verification message, reload the user before reading `IsEmailVerified` again:

```csharp
var user = CrossFirebaseAuth.Current.CurrentUser;
if(user is not null) {
    await user.ReloadAsync();
    var isVerified = user.IsEmailVerified;
}
```

## Error handling

Native Firebase Auth failures are wrapped in `CrossPlatformFirebaseAuthException`. On Android, that covers every Java exception that the native SDK throws or reports from the members of `IFirebaseAuth` and `IFirebaseUser`, synchronous ones included, not only Firebase ones. For example, an empty email or password surfaces as `CrossPlatformFirebaseAuthException` with a `Java.Lang.IllegalArgumentException` as `InnerException` and a null `NativeErrorCode`. On iOS, it covers every `NSError` that the native SDK reports. Managed exceptions propagate unchanged.

The wrapper preserves the original native exception in `InnerException` and exposes stable inspection fields for the native exception type, domain, code, and message.

`FirebaseAuthErrorClassifier.TryClassify(...)` is an optional, best-effort helper for common failures such as invalid credentials, missing users, user collisions, weak passwords, recent-login requirements, and throttling. Call it explicitly in your app code when you want a simple cross-platform branch. When classification returns `null`, fall back to `NativeExceptionTypeName`, `NativeErrorDomain`, `NativeErrorCode`, `NativeErrorMessage`, or `InnerException`.

```csharp
public async Task<string?> SignInAsync(string email, string password)
{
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

### Credentials for linking and reauthentication

Linking takes a credential, as in the native SDKs, and is a member of the user. `LinkWithEmailAndPasswordAsync` is removed:

```csharp
// Before
await auth.LinkWithEmailAndPasswordAsync(email, password);

// After
var credential = EmailAuthProvider.GetCredential(email, password);
await auth.CurrentUser!.LinkWithCredentialAsync(credential);
```

`LinkWithEmailAndPasswordAsync` threw its own error when no user was signed in: `FirebaseException` on Android and `InvalidOperationException` on iOS. Check `CurrentUser` for `null` instead.

`ReloadCurrentUserAsync` is removed. It threw `FirebaseException` when no user was signed in:

```csharp
// Before
await auth.ReloadCurrentUserAsync();

// After
await auth.CurrentUser!.ReloadAsync();
```

The platform classes `EmailAuth` no longer have `GetCredentialAsync`. Use `EmailAuthProvider.GetCredential(email, password)`.

If you signed in or linked with a native credential through the native SDK, you can wrap it with `ToAbstract()` and pass it to the plugin instead. See [Native provider credentials](#native-provider-credentials). In files that import both `Firebase.Auth` and `Plugin.Firebase.Auth`, the names `AuthCredential`, `EmailAuthProvider` and `PhoneAuthProvider` are now ambiguous and need an alias.

Apps that implement or mock the interfaces need to add `IFirebaseAuth.SignInWithCredentialAsync`, `IFirebaseUser.LinkWithCredentialAsync` and `IFirebaseUser.ReauthenticateAsync`, and remove the members above.

### Sign-in results

The sign-in members and `CreateUserAsync` return an [`AuthResult`](#sign-in-results) instead of the user:

```csharp
// Before
var user = await auth.SignInWithEmailAndPasswordAsync(email, password);

// After
var result = await auth.SignInWithEmailAndPasswordAsync(email, password);
var user = result.User;
```

- `User` can be `null` on Android if the native result has no user. The plugin no longer throws `FirebaseException` in that case.
- `CreateUserAsync` of the `EmailAuth` platform classes returns an `AuthResult` too.
- The platform extensions `ToAbstract` for a native user and for a native `IUserInfo` no longer have the `additionalUserInfo` parameter. The one for `IUserInfo` used the profile's `email` entry when the provider had no email address. Read it from `AdditionalUserInfo.Profile` instead.
- Apps that implement or mock `IFirebaseAuth` need to change the return types. `AuthResult` and `AdditionalUserInfo` have public constructors.

### Password reset email

`SendPasswordResetEmailAsync()` without an email address is removed. It has no native counterpart, and it threw `FirebaseException` when no user was signed in or the user had no email address:

```csharp
// Before
await auth.SendPasswordResetEmailAsync();

// After
await auth.SendPasswordResetEmailAsync(auth.CurrentUser!.Email!);
```

### Phone number verification

`VerifyPhoneNumberAsync` returns the verification ID, and the caller creates the credential, as in the native SDKs. `SignInWithPhoneNumberVerificationCodeAsync` and `LinkWithPhoneNumberVerificationCodeAsync` are removed:

```csharp
// Before
await auth.VerifyPhoneNumberAsync(phoneNumber);
await auth.SignInWithPhoneNumberVerificationCodeAsync(code);
// or
await auth.LinkWithPhoneNumberVerificationCodeAsync(code);

// After
var result = await auth.VerifyPhoneNumberAsync(phoneNumber);
var credential = PhoneAuthProvider.GetCredential(result.VerificationId!, code);
await auth.SignInWithCredentialAsync(credential);
// or
await auth.CurrentUser!.LinkWithCredentialAsync(credential);
```

On Android, `VerificationId` can be `null`. See [Credentials that Android retrieves](#credentials-that-android-retrieves).

`LinkWithPhoneNumberVerificationCodeAsync` threw its own error when no user was signed in: `FirebaseException` on Android and `InvalidOperationException` on iOS. Check `CurrentUser` for `null` instead.

`UpdatePhoneNumberAsync` takes the credential too:

```csharp
// Before
await auth.CurrentUser!.UpdatePhoneNumberAsync(verificationId, code);

// After
var credential = PhoneAuthProvider.GetCredential(verificationId, code);
await auth.CurrentUser!.UpdatePhoneNumberAsync(credential);
```

The platform classes `PhoneNumberAuth` no longer have `GetCredentialAsync`. Their `VerifyPhoneNumberAsync` returns a `PhoneVerificationResult` on Android and the verification ID on iOS.

Apps that implement or mock `IFirebaseAuth` need to change the return type of `VerifyPhoneNumberAsync`, add its overload with a timeout and resend token, and remove the two members above. Apps that implement or mock `IFirebaseUser` need to change the parameters of `UpdatePhoneNumberAsync`.

### Java exceptions on Android

On Android, Java exceptions that aren't Firebase exceptions, such as the `Java.Lang.IllegalArgumentException` that the native SDK throws for an empty email or password, now surface as `CrossPlatformFirebaseAuthException` with the Java exception as `InnerException`. A `catch` for the Java type no longer matches. `SendEmailVerificationAsync` reports them through the returned `Task` instead of throwing before the `Task` is returned. Synchronous members, such as `UseEmulator` with an empty host, throw `CrossPlatformFirebaseAuthException` too.

### Android phone verification

On Android, `VerifyPhoneNumberAsync` now completes once the verification code has been sent, as on iOS. Previously it completed right after starting native verification. This changes behavior in these ways:

- Verification failures, such as an invalid phone number or an exceeded SMS quota, fault the task with `CrossPlatformFirebaseAuthException`. Previously they were dropped, and the next sign-in or link call failed or used an old verification ID.
- If the native SDK reports no sent code, completion or failure within 60 seconds, for example because it dropped the callbacks when the activity stopped, the task faults with `TimeoutException`.
- Code that blocks on the task from the UI thread, with `Wait()` or `Result`, now deadlocks because Android delivers the callbacks on the main thread. Await the task instead.
- A repeat call for a number that already received a code still doesn't force a new SMS, and completes right away with the earlier verification ID until the 60-second timeout. After that it starts a new verification and waits for it. For a "Resend" button, see [Timeout and resending a code](#timeout-and-resending-a-code). A call for the same number while the previous call is still pending shares that call's result.
- A verification that Firebase completes before a code is sent completes the task with that credential. In firebase-auth 23.x that happens for natively configured test numbers. Previously the credential was ignored.

### Typed claim reads

`IAuthTokenResult.GetClaim<T>` now converts numeric claims to the requested type, with the same rules on both platforms:

- A numeric claim can be read as any numeric type (including `decimal`), an enum, or a nullable form of either. Previously Android threw `InvalidCastException` unless `T` was exactly the type the native SDK parsed the claim into, so `GetClaim<long>` failed for a small value. iOS returned `null` for `decimal`, so the call threw `NullReferenceException`.
- A value outside the range of `T` throws `OverflowException`. Previously iOS wrapped it: a claim of 300 read as `byte`, or as a `byte`-backed enum, became 44. Enums are range checked against their underlying type, not against their defined members.
- A fractional value read as an integral type or an enum truncates toward zero, so 2.7 becomes 2 and -2.7 becomes -2. The range check uses the value before truncation, so 2147483647.9 read as `int` or -0.5 read as `uint` throws `OverflowException`. NaN and infinity throw `OverflowException` when read as an integral type, an enum, or `decimal`. A value that would round to infinity when read as `float` throws `OverflowException`.
- Claims are not coerced between JSON types. A string or boolean claim read as a number, a numeric or boolean claim read as `string`, a numeric claim read as `bool`, and any claim read as `char` throw `InvalidCastException`. Android already threw in these cases. iOS used to return 1 or 0 for a boolean read as a number, whether a number was non-zero for a number read as `bool`, `null` for a number or boolean read as `string`, and a character made from the low byte of a number read as `char`.
- The elements of a requested list type, such as `GetClaim<List<long>>`, and the values of a requested dictionary type follow the same rules:
  - On iOS, a number in a list or dictionary requested with `string` elements used to become `null`, and with `bool` elements `true` or `false`. It now throws `InvalidCastException`. A number that doesn't fit a numeric element type throws `OverflowException` instead of wrapping.
  - On Android, numbers in a list or dictionary requested with a numeric element type now convert to it. Previously any element type other than the one the native SDK parsed the number into threw `ArgumentException`.
  - The exception was a dictionary inside a list, whose values went through `Convert.ChangeType`. That rounded fractions (2.7 read as `long` became 3) and coerced between types, for example `"123"` to 123 and `true` to 1.
  - A number in a list requested with `string` or `bool` elements, or in a dictionary requested with `string` or `bool` values, now throws `InvalidCastException`. Previously Android converted dictionary values requested as `string` with `ToString()`, so `GetClaim<Dictionary<string, string>>` returned `"7"` for a numeric value.
  - An object or array read as a type that isn't a dictionary or list, for example a nested object in a dictionary requested with `string` values, throws `InvalidCastException`. Previously it threw `ArgumentException`, or on Android became the object's `ToString()` text when it was a dictionary value requested as `string`.
- A `double` claim value read as `decimal` is converted from its shortest round-trip text, which has up to 17 significant digits. Previously only 15 were kept, so 9007199254740994 read as `decimal` became 9007199254740990. A `decimal` has at most 28 decimal places, so a small value can lose significant digits or become zero: 1.2345678901234568e-22 becomes 1.234568e-22, and 1e-30 becomes 0.
- On iOS, the native JSON parser stores some numbers that don't fit a 64-bit integer or a `double`, such as integers outside the 64-bit range, as `NSDecimalNumber`. A typed numeric read now converts and range checks these from the digits the parser stored, instead of from a rounded `double`:
  - -9223372036854775809 read as `long` throws `OverflowException`. Previously it rounded to -2^63 and returned `long.MinValue`.
  - 9223372036854775806.9 read as `long` returns 9223372036854775806. Previously it rounded to 2^63 and threw `OverflowException`.
  - Read as `float` or `double`, the value is correctly rounded from its stored digits. Read as `decimal`, it is range checked and then rounded to the 28 or 29 significant digits and at most 28 decimal places a `decimal` holds. So 79228162514264337593543950335.1 throws `OverflowException`, and a small value can lose digits or become zero, as above.
  - Digits the parser has already rounded away can't be recovered. For example, it parses 1.0000000000000001 as 1, and 255.00000000000000000000000000000000000000000001 as 255, which then fits a `byte`.
  - Android parses such numbers as `double`, so there they keep only `double` precision, and the same claim can convert differently on the two platforms. Untyped reads (`Claims`, or `GetClaim<object>`) still return these numbers as `double` on iOS, now the same correctly rounded `double` as `GetClaim<double>`. Previously the last digits could be off.

A JSON `null` inside a list or object claim is kept as `null` when the requested element or value type can hold it, such as `List<long?>`, `List<string>` or `Dictionary<string, object>`. Read into a non-nullable value type, such as `List<long>` or `Dictionary<string, bool>`, it throws `ArgumentNullException`. Previously, on iOS, a `null` inside a list claim threw `NullReferenceException` for every element type, also when the list was read through `Claims` (#777).

On iOS, read each claim as its JSON type and convert it in your own code if you relied on the old coercions.

`GetClaim<T>` throws `KeyNotFoundException` on both platforms when the token has no claim with the requested key. Previously iOS threw `NullReferenceException` (#778). Android already threw `KeyNotFoundException`. If you caught `NullReferenceException` for a missing claim on iOS, catch `KeyNotFoundException` instead, or check `Claims.ContainsKey(key)` first.

## Release notes
- Next
  - **Breaking:** Remove the `createsUserAutomatically` parameter from `SignInWithEmailAndPasswordAsync`. It now only signs in; call `CreateUserAsync` to create accounts (#764).
  - **Breaking:** Remove `LinkWithEmailAndPasswordAsync`. Create a credential with `EmailAuthProvider` and pass it to `CurrentUser.LinkWithCredentialAsync` (#1050).
  - **Breaking:** Remove `ReloadCurrentUserAsync()`. Use `CurrentUser.ReloadAsync()` (#1050).
  - **Breaking:** `VerifyPhoneNumberAsync` returns a `PhoneVerificationResult` with the verification ID. Remove `SignInWithPhoneNumberVerificationCodeAsync` and `LinkWithPhoneNumberVerificationCodeAsync`. Create a credential with `PhoneAuthProvider` and pass it to `SignInWithCredentialAsync` or `CurrentUser.LinkWithCredentialAsync` (#896).
  - **Breaking:** `IFirebaseUser.UpdatePhoneNumberAsync` takes an `AuthCredential` instead of a verification ID and code.
  - **Breaking:** Remove `SendPasswordResetEmailAsync()`. Pass the email address to `SendPasswordResetEmailAsync(email)` (#1083).
  - **Breaking:** The sign-in members and `CreateUserAsync` return an `AuthResult` with the user, the additional user info and the credential of the native result. Remove the `additionalUserInfo` parameters of the `ToAbstract` platform extensions (#1086).
  - Add `AuthCredential`, `EmailAuthProvider`, `PhoneAuthProvider`, `IFirebaseAuth.SignInWithCredentialAsync`, `IFirebaseUser.LinkWithCredentialAsync` and `IFirebaseUser.ReauthenticateAsync` (#1050).
  - Add `IFirebaseUser.ReloadAsync()`.
  - Android: `VerifyPhoneNumberAsync` completes when the code is sent and faults on verification failure, or with `TimeoutException` if the native SDK reports nothing within 60 seconds. See the migration notes above.
  - Android: add a `VerifyPhoneNumberAsync` overload that takes the timeout and a resend token, to request a new SMS, and hand out the credential that Android retrieves itself (#896, #1066).
  - `SignInWithEmailAndPasswordAsync` calls the native sign-in with email and password instead of signing in with a credential. Remove `GetCredentialAsync` from the `EmailAuth` platform classes (#1084).
  - Android: `SignInWithEmailLinkAsync` returns the user of the native result instead of `CurrentUser` (#1085).
  - `GetClaim<T>` converts numeric claims to any requested numeric or enum type on both platforms, truncates fractional values toward zero, throws `OverflowException` for out-of-range values, and throws `InvalidCastException` instead of coercing claims between JSON types (issues #709, #710).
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
