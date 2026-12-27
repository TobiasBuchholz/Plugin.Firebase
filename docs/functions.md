# Functions

Cloud Functions for Firebase is a serverless framework that lets you automatically run backend code in response to events triggered by Firebase features and HTTPS requests. Your JavaScript or TypeScript code is stored in Google's cloud and runs in a managed environment. There's no need to manage and scale your own servers.

## Installation
### Nuget
[![NuGet](https://img.shields.io/nuget/v/plugin.firebase.functions.svg?maxAge=86400&style=flat)](https://www.nuget.org/packages/Plugin.Firebase.Functions/)

> Install-Package Plugin.Firebase.Functions

## Setup

- Follow the instructions for the [basic setup](https://github.com/TobiasBuchholz/Plugin.Firebase/blob/master/README.md#basic-setup)
- Enable Cloud Functions at your project in the [Firebase Console](https://console.firebase.google.com/)
- [Deploy](https://firebase.google.com/docs/functions/get-started?hl=en) your own function
- Call `CrossFirebaseFunctions.Initialize(string region)` if your functions are deployed outside the default `us-central1` region

Call `CrossFirebaseFunctions.Initialize(string region)` before accessing `CrossFirebaseFunctions.Current` or `CrossFirebaseFunctions.IsSupported`. If you change the region after `Current` has already been created, reacquire `CrossFirebaseFunctions.Current` before creating new callable references. Existing `IFirebaseFunctions` and `IHttpsCallable` references keep using the instance they were created from.

## Usage

Take a look at the [documentation](https://firebase.google.com/docs/functions/callable?hl=en#call_the_function) for the official Firebase Cloud Function SKDs, because Plugin.Firebase's code is abstracted but still very similar.

Since code should be documenting itself you can also take a look at the following classes:
- [src/.../IFirebaseFunctions.cs](https://github.com/TobiasBuchholz/Plugin.Firebase/blob/master/src/Functions/Shared/IFirebaseFunctions.cs)
- [src/.../IHttpsCallable.cs](https://github.com/TobiasBuchholz/Plugin.Firebase/blob/master/src/Functions/Shared/IHttpsCallable.cs)
- [tests/.../FunctionsFixture.cs](https://github.com/TobiasBuchholz/Plugin.Firebase/blob/master/tests/Plugin.Firebase.IntegrationTests/Functions/FunctionsFixture.cs)
- [tests/cloud-functions/.../index.ts](https://github.com/TobiasBuchholz/Plugin.Firebase/blob/master/tests/cloud-functions/functions/src/index.ts)

## Next-release migration notes

`IHttpsCallable.CallAsync(dataJson)` now sends any JSON value as the request data, as the callable protocol allows: an object, array, string, number, boolean or `null`. Previously Android rejected top-level strings, numbers, booleans and most arrays; it sent an empty array as `{}` and an array of pairs, such as `[["id",1]]`, as an object. iOS rejected top-level strings, numbers, booleans and `null`.

On Android, a top-level number beyond 2^53, or a flat array containing one, such as `[9007199254740993]`, used to be rejected and is now sent, possibly rounded. Send exact identifiers as strings.

On Android, `dataJson` is now parsed as strict JSON, as iOS already did. Input that Gson's lenient mode used to accept now throws Gson's `JsonSyntaxException` before the request is sent. iOS already threw a `FirebaseException` for the same input. Affected input includes:

- Raw control characters inside a string, such as a literal line break or tab in a hand-built `{"note":"..."}` payload. This is the most likely breakage. Gson reports `Unescaped control characters`; write them as `\n` or `\t` instead.
- Unquoted or single-quoted names and strings, such as `{key:'value'}`.
- Comments, and `NaN` used as a value.

Pass standard JSON, for example by building it with `System.Text.Json`, which escapes control characters.

Android and iOS still handle a few inputs differently:

- When an object repeats a name, Android keeps the last value and iOS keeps the first. Previously Android threw for a repeated top-level name.
- On Android, an empty or whitespace-only `dataJson`, or `null` followed by other text, is still sent as `null`. iOS throws.
- Android reads every number as a double, so integers beyond 2^53 (9007199254740992) can be rounded before they are sent. iOS keeps integers that fit in 64 bits exact, but a Node.js function still receives them as a double. Send exact identifiers as strings.

`CallAsync<string>` returns a string response exactly as the function sent it, as the native SDKs do. A string that holds JSON text is no longer decoded: a function that returns `JSON.stringify("hi")` gives `"hi"` with the quotes, and `JSON.stringify(null)` gives the text `null`. Previously the quoted text was decoded to `hi` and the text `null` to `null`. Nothing fails at compile time, so check each `CallAsync<string>` call whose function returns JSON text. Return the value itself from the function, or decode the text in the app:

```c#
var text = JsonSerializer.Deserialize<string>(await callable.CallAsync<string>());
```

Other response types still parse a string that holds JSON text, so `CallAsync<MyType>` keeps working for a function that returns `JSON.stringify(value)`.

An explicit `null` property in a callable's object response is now passed to the response type on Android, as on iOS. Use a nullable type such as `int?` for any property the function can return as `null`; a non-nullable value type throws `JsonException`.

## Release notes
- Version 4.0.0
  - Fixed typed callable responses for native object, array, scalar, and null payloads
- Version 3.1.1
  - Using AdamE.Firebase.iOS.* minimum version 11
- Version 3.1.0
  - Update to .net8
- Version 3.0.0
  - Swapped Xamarin.Firebase.iOS.CloudFunctions (native SDK 8.10.0) for AdamE.Firebase.iOS.CloudFunctions (native SDK 10.24.0)
- Version 2.0.3
  - Added support for non-default regions
- Version 2.0.2
  - Bumped up Xamarin.Firebase.Functions package to version 120.3.1.3
- Version 2.0.1
  - Remove unnecessary UseMaui property from csproj files
  - Readd net6.0 tfm
