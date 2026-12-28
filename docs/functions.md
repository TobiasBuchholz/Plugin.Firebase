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

Pass a .NET value to `IHttpsCallable.CallAsync`. For example, a function that reads `input_value` and returns an object with an integer `output_value` can be called like this.

```csharp
var callable = CrossFirebaseFunctions.Current.GetHttpsCallable("returnObjectPayload");
var request = new Dictionary<string, object?> { ["input_value"] = 123 };
var result = await callable.CallAsync(request);

if (result is IDictionary<string, object?> fields && fields["output_value"] is long output)
{
    Console.WriteLine(output);
}
```

### Supported values

The same rules apply inside maps and lists. `CallAsync()` and `CallAsync(null)` both send null. A null map entry keeps its key.

| Request | Result for the corresponding native type |
|---|---|
| `IDictionary<string, object?>` or `System.Collections.IDictionary` with string keys | `IDictionary<string, object?>` |
| `IList<object?>` or `System.Collections.IList`, including one-dimensional arrays | `IList<object?>` |
| `sbyte`, `byte`, `short`, `ushort`, `int`, `uint`, `long`, `ulong` up to `long.MaxValue` | `long` |
| Finite `float` or `double` | `double` |
| `string`, `bool`, `null` | The same value |

Unsupported request values such as arbitrary models, `decimal`, non-string keys and circular references throw `ArgumentException` before the call is sent.

The result type follows the number the native SDK receives. The [callable protocol](https://firebase.google.com/docs/functions/callable-reference#serialization) and backend can change numeric types. For example, a JavaScript function can return an integer for `1.0` and lose precision for integers above 2⁵³. Send exact identifiers as strings.

If a function returns a protocol-wrapped `UInt64Value` above `long.MaxValue`, iOS throws `OverflowException` when converting the result. The Android SDK rejects that value during decoding. This applies to nested values too.

### Reading a model

Choose the serializer and options in your app. For example, with `System.Text.Json`, a function returning an object can be mapped to an app-defined `Reply` record with an `OutputValue` property.

```csharp
var options = new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower };
var reply = JsonSerializer.SerializeToElement(result, options).Deserialize<Reply>(options);
```

If the function returns JSON **text** using `JSON.stringify`, parse that string directly. For example, with a [source-generated context](https://learn.microsoft.com/dotnet/standard/serialization/system-text-json/source-generation) configured for `Reply` and the function's property names, use `JsonSerializer.Deserialize(text, AppJsonContext.Default.Reply)`. In trimmed or Native AOT apps, use source-generated metadata for all types you serialize or deserialize, including runtime types inside collections, or read the fields directly.

See the [Firebase callable guide](https://firebase.google.com/docs/functions/callable#call_the_function), the [integration tests](https://github.com/TobiasBuchholz/Plugin.Firebase/tree/development/tests/Plugin.Firebase.IntegrationTests/Functions) and their [test functions](https://github.com/TobiasBuchholz/Plugin.Firebase/blob/development/tests/cloud-functions/functions/src/index.ts).

## Next-release migration notes

**Review every existing `CallAsync` call, even if it still compiles.** The two Functions 4.0.0 methods are replaced by `Task<object?> CallAsync(object? data = null)`. A positional string argument now reaches the function as literal text. For example, these calls send different values.

```csharp
await callable.CallAsync("{\"input_value\":123}"); // A string containing JSON
await callable.CallAsync(new Dictionary<string, object?> { ["input_value"] = 123 }); // An object
```

- Replace serialized arguments, including calls to `ToJson()`, with the actual values. Replace the named argument `dataJson:` with `data:`.
- Replace `CallAsync<TResponse>` with `CallAsync` and read or convert the result in the app. A native null always returns C# `null`.
- Strings retain their quotes, escapes and whitespace. A function returning `JSON.stringify("hi")` returns the four characters `"hi"` including the quotes. `JSON.stringify(null)` returns the text `null`. Parse these strings in the app if you need the encoded values.
- Update custom implementations of `IHttpsCallable` and rebuild dependents against the new interface.

## Release notes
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
