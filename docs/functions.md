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

If a function returns the text `null`, for example from `JSON.stringify(null)`, `CallAsync<string>` returns `null`, as it does for a null result.

`CallAsync<string>` decodes a string that is itself a complete JSON string literal: if a function returns `"42"`, including both quote characters, the result is `42` without them. In the **next Functions release**, other text passes through unchanged, so the plain text `42` gives the same result and the two can't be told apart. Functions 4.0.0 throws `JsonException` for text that isn't a JSON string literal or `null`.

Since code should be documenting itself you can also take a look at the following classes:
- [src/.../IFirebaseFunctions.cs](https://github.com/TobiasBuchholz/Plugin.Firebase/blob/master/src/Functions/Shared/IFirebaseFunctions.cs)
- [src/.../IHttpsCallable.cs](https://github.com/TobiasBuchholz/Plugin.Firebase/blob/master/src/Functions/Shared/IHttpsCallable.cs)
- [tests/.../FunctionsFixture.cs](https://github.com/TobiasBuchholz/Plugin.Firebase/blob/master/tests/Plugin.Firebase.IntegrationTests/Functions/FunctionsFixture.cs)
- [tests/cloud-functions/.../index.ts](https://github.com/TobiasBuchholz/Plugin.Firebase/blob/master/tests/cloud-functions/functions/src/index.ts)

## Next-release migration notes

`IHttpsCallable.CallAsync(dataJson)` now sends any JSON value as the request data, as the callable protocol allows: an object, array, string, number, boolean or `null`. Previously Android rejected top-level arrays, strings, numbers and booleans, and iOS rejected top-level strings, numbers, booleans and `null`.

On Android, `dataJson` is now parsed as strict JSON, as iOS already did. Input that Gson's lenient mode used to accept now throws Gson's `JsonSyntaxException` before the request is sent. iOS already threw a `FirebaseException` for the same input. Affected input includes:

- Raw control characters inside a string, such as a literal line break or tab in a hand-built `{"note":"..."}` payload. This is the most likely breakage. Gson reports `Unescaped control characters`; write them as `\n` or `\t` instead.
- Unquoted or single-quoted names and strings, such as `{key:'value'}`.
- Comments, and `NaN` used as a value.

Pass standard JSON, for example by building it with `System.Text.Json`, which escapes control characters.

Android and iOS still handle a few inputs differently:

- When an object repeats a name, Android keeps the last value and iOS keeps the first. Previously Android threw for a repeated top-level name.
- On Android, an empty or whitespace-only `dataJson`, or `null` followed by other text, is still sent as `null`. iOS throws.

An explicit `null` property in a callable's object response is now passed to the response type on Android, as on iOS. Use a nullable type such as `int?` for any property the function can return as `null`; a non-nullable value type throws `JsonException`.

## Release notes
- Next
  - Fixed typed callable responses for native object, array, scalar, and null payloads. Version 4.0.0 deserialized the `ToString()` text of the native result, which isn't valid JSON for objects, for example.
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
