# Firestore

Cloud Firestore is a flexible, scalable database for mobile, web, and server development from Firebase and Google Cloud. Like Firebase Realtime Database, it keeps your data in sync across client apps through realtime listeners and offers offline support for mobile and web so you can build responsive apps that work regardless of network latency or Internet connectivity. Cloud Firestore also offers seamless integration with other Firebase and Google Cloud products, including Cloud Functions.

## Installation
### Nuget
[![NuGet](https://img.shields.io/nuget/v/plugin.firebase.firestore.svg?maxAge=86400&style=flat)](https://www.nuget.org/packages/Plugin.Firebase.Firestore/)

> Install-Package Plugin.Firebase.Firestore

## Setup

- Follow the instructions for the [basic setup](https://github.com/TobiasBuchholz/Plugin.Firebase/blob/master/README.md#basic-setup)
- Enable Cloud Firestore at your project in the [Firebase Console](https://console.firebase.google.com/)

## Usage

To be able to fetch your data from Firestore, create a POCO that implements the `IFirestoreObject` interface and has a public parameterless constructor. Use the `FirestoreDocumentId` and `FirestoreProperty` attributes to hook up its properties. For example:

> Firestore's reflection-based model mapping is not currently compatible with full trimming or Native AOT.
> For the other iOS Native AOT requirements, see [iOS NativeAOT (`PublishAot`)](https://github.com/TobiasBuchholz/Plugin.Firebase/blob/development/README.md#ios-nativeaot-publishaot) in the README.

```c#

public sealed class Pokemon : IFirestoreObject
{
    [FirestoreDocumentId]
    public string Id { get; private set; }

    [FirestoreProperty("name")]
    public string Name { get; private set; }

    [FirestoreProperty("weight_in_kg")]
    public double WeightInKg { get; private set; }

    [FirestoreProperty("height_in_cm")]
    public float HeightInCm { get; private set; }

    [FirestoreProperty("sighting_count")]
    public long SightingCount { get; private set; }

    [FirestoreProperty("is_from_first_generation")]
    public bool IsFromFirstGeneration { get; private set; }

    [FirestoreProperty("poke_type")]
    public PokeType PokeType { get; private set; }

    [FirestoreProperty("moves")]
    public IList<string> Moves { get; private set; }
    
    [FirestoreProperty("first_sighting_location")]
    public SightingLocation FirstSightingLocation { get; private set; }

    [FirestoreProperty("items")]
    public IList<SimpleItem> Items { get; private set; }

    [FirestoreProperty("creation_date")]
    public DateTimeOffset CreationDate { get; private set; }

    [FirestoreServerTimestamp("server_timestamp")]
    public DateTimeOffset ServerTimestamp { get; private set; }

    [FirestoreProperty("original_reference")]
    public IDocumentReference OriginalReference { get; private set; }

}
```

This class is represented in firestore like this:

![firestore_poco.png](../art/firestore_poco.png)

A stored array can contain `null` entries. Reading it into a list property keeps them as `null` when the element type is a reference type such as `string` or `object`, or a nullable value type such as `int?`. A list of a non-nullable value type such as `IList<int>` can't hold `null`, so reading an array with a `null` entry into it throws an `ArgumentNullException` when you read `snapshot.Data`. The same applies to a `null` value read into a dictionary with a non-nullable value type, such as `Dictionary<string, int>`, dates included. Both platforms behave the same way.

A stored `null` read into a `[FirestoreProperty]` property replaces the property's initial value with `null` if its type is a reference type or a nullable value type. A property of a non-nullable value type, such as `int`, `bool`, an enum, `char` or a struct model, throws an `InvalidCastException` when you read `snapshot.Data`. Only `DateTime` and `DateTimeOffset` get their default value instead, because a server timestamp is `null` in local snapshots until the server confirms the write. A field that is missing from the document leaves the property unchanged.

### Writing numbers

Firestore stores every number as a signed 64-bit integer or a double. Android and iOS convert .NET numbers the
same way wherever they are written: model properties, dictionary values, list elements, `FieldValue.ArrayUnion` and
`ArrayRemove` elements and query operands.

| .NET type | Stored as |
|---|---|
| `sbyte`, `byte`, `short`, `ushort`, `int`, `uint`, `long` | 64-bit integer |
| `ulong` | 64-bit integer. Values above `long.MaxValue` throw `ArgumentException`. |
| `float`, `double` | double. A `float` is widened, so `0.1f` is stored as `0.10000000149011612`. |
| enum | Its underlying value, under the rules above. |
| `decimal` | Not supported. Throws `ArgumentException`, because Firestore has no decimal type. |
| `char` | Not supported. Throws `ArgumentException`, because Firestore has no character type. |
| `nint`, `nuint`, `Half`, `Int128`, `UInt128`, `BigInteger` | Not supported. Throws `ArgumentException`. |
| `byte[]`, `sbyte[]` | Not supported. Throws `ArgumentException`, because this API doesn't map Firestore bytes (Blob) values. |

Nullable forms follow the rules of their underlying type, and `null` is stored as a Firestore null. To store an
unsupported value, convert it explicitly first, for example `(double) price`.

Documents can also be read as raw dictionaries when the field set is not known at compile time:
```c#
var snapshot = await CrossFirebaseFirestore.Current
    .GetDocument("pokemons/1")
    .GetDocumentSnapshotAsync<Dictionary<string, object>>();

var data = snapshot.Data;
var name = data["name"] as string;
```

A snapshot converts its data the first time `Data` is read. For a class model, later reads of the same snapshot return that same instance, so changes you make to it stay visible through the snapshot, but they are not written to Firestore. A failed conversion isn't kept, so the next read of `Data` tries again. Query snapshots likewise return the same document snapshots each time you enumerate `Documents`, `DocumentChanges` or `GetDocumentChanges(...)`. Each of those lists has its own snapshots, so a change made through `Data` in one list isn't visible in another.

On Android, accessing `Documents` wraps the entire result even if you only read the first item. Each cached document holds a JNI global reference while the query snapshot is reachable. The document list and each distinct change list retain their own references. Page large queries with `LimitedTo` and a cursor such as `StartingAfter`, and release earlier snapshots as you go.

### Restarting Firestore

After awaiting `TerminateAsync()`, only `ClearPersistenceAsync()` is supported on the terminated native instance. On Android, a call such as `GetDocumentSnapshotAsync<T>()` on an existing reference can fail with `CrossPlatformFirebaseFirestoreException` whose `InnerException` is the native `Java.Lang.IllegalStateException`. On iOS, other operations can raise an Objective-C exception. Call `Restart()` to switch the wrapper to a fresh native instance. Reapply any custom `Settings` and call `UseEmulator` again if applicable before using it. Obtain new document, collection and query references.

### Updating fields

`UpdateDataAsync` on a document and `UpdateData` on a batch or transaction take a dictionary whose keys are either
strings or `FieldPath` objects. Both can be mixed in one update.

- A string key is split on dots, so `"scores.total"` updates the `total` entry of the `scores` map.
- A `FieldPath` key takes each field name literally. Use one when a field name itself contains a dot, such as an email
  address. The string `"scores.a@b.com"` would write to `com` in a map called `a@b` instead.

```c#
await CrossFirebaseFirestore.Current
    .GetDocument("games/1")
    .UpdateDataAsync(new Dictionary<object, object?> {
        { "scores.total", FieldValue.IntegerIncrement(5) },
        { FieldPath.Of(["scores", "a@b.com"]), 5 }
    });
```

`SetDataAsync` and `SetData` don't take `FieldPath` keys. Their dictionary keys are field names and aren't split on
dots, so nest dictionaries to write a map.

Every other key has to be a string: in `SetDataAsync`, `SetData` and `AddDocumentAsync`, at the top level of an update,
and in maps inside written values. Any other key throws `ArgumentException` and nothing is written. Inside a
transaction's update function, `RunTransactionAsync` reports it as described in [Error handling](#error-handling).

### Error handling

Every Java exception (Android) or `NSError` (iOS) that the native Firestore SDK throws or reports from the calls below
surfaces as `CrossPlatformFirebaseFirestoreException` (`Plugin.Firebase.Core.Exceptions`). That covers the tasks
returned by `IFirebaseFirestore`, `IDocumentReference`, `ICollectionReference`, `IQuery` and `IWriteBatch`, the
exception thrown by `ITransaction.GetDocument`, and the error passed to the `onError` callback of
`AddSnapshotListener`. On Android it also covers what the native SDK throws from the synchronous members of these
interfaces, such as `GetDocument(path)`, the query builders, and the write methods of `IWriteBatch` and `ITransaction`. The type derives from `CrossPlatformFirebaseException`, the base that
`CrossPlatformFirebaseAuthException` shares, and from `FirebaseException`. It keeps the native exception as
`InnerException` and passes the native metadata through:

| Property | Android | iOS |
| --- | --- | --- |
| `NativeExceptionTypeName` | Java canonical class name, e.g. `com.google.firebase.firestore.FirebaseFirestoreException` | `NSError` |
| `NativeErrorCode` | `FirebaseFirestoreException.Code` name, e.g. `INVALID_ARGUMENT`; `null` for other exceptions | `FirestoreErrorCode` name, e.g. `InvalidArgument`; for other domains or unnamed codes, the number formatted with the invariant culture |
| `NativeErrorDomain` | `null` | `NSError` domain, e.g. `FIRFirestoreErrorDomain` |
| `NativeErrorMessage` | The exception message | The `NSError` localized description |

On Android, argument validation by the native SDK in these calls is wrapped too. For example, updating the invalid field
path `a..b` fails with a `CrossPlatformFirebaseFirestoreException` whose `InnerException` is a
`Java.Lang.IllegalArgumentException`, and so does filtering a query on it. On iOS, argument validation
raises an Objective-C exception, which isn't wrapped. Managed exceptions, such as data conversion errors, propagate
unchanged.

In shared code, match both native spellings of `NativeErrorCode`. For example, permission denial is
`PERMISSION_DENIED` on Android and `PermissionDenied` on iOS.

```c#
try {
    await CrossFirebaseFirestore.Current.GetDocument("pokemons/1").UpdateDataAsync(("name", "Bulbasaur"));
} catch(CrossPlatformFirebaseFirestoreException e)
    when(e.NativeErrorCode is "PERMISSION_DENIED" or "PermissionDenied") {
    Console.WriteLine("Write denied.");
} catch(CrossPlatformFirebaseFirestoreException e) {
    Console.WriteLine($"{e.NativeErrorDomain} {e.NativeErrorCode}: {e.NativeErrorMessage}");
}
```

Transactions follow the same rules, with one addition. If the update function passed to `RunTransactionAsync`
throws, the transaction is aborted without committing and `RunTransactionAsync` throws a `FirebaseException` whose
`InnerException` is the original exception, on both platforms. A `CrossPlatformFirebaseFirestoreException` that the
plugin raised for a native Firestore error, for example from a failed `ITransaction.GetDocument`, is instead handed
back to the native SDK when the update function lets it propagate. Its `InnerException` is the native
`FirebaseFirestoreException` on Android, or the `NSErrorException` for a `FIRFirestoreErrorDomain` error on iOS. The
native SDK applies its transaction retry rules to that error on both platforms. If the error is retryable, such as
`ABORTED` because a document changed between two reads, the transaction is retried and the update function runs
again. Otherwise, or once no retries are left, `RunTransactionAsync` throws a
`CrossPlatformFirebaseFirestoreException` for the same native error; it isn't wrapped again. On Android the same
applies to a native `FirebaseFirestoreException` that the update function throws directly.

Only the exception that the update function throws is checked. If you catch a failed read and throw your own
exception, even one that keeps the Firestore exception as `InnerException`, the transaction is aborted without a retry
and `RunTransactionAsync` throws a `FirebaseException` whose `InnerException` is your exception. A
`CrossPlatformFirebaseFirestoreException` that doesn't carry a native Firestore error, for example one you construct
yourself or, on Android, one whose `InnerException` is a Java exception other than `FirebaseFirestoreException`, also aborts the transaction without a retry, and `RunTransactionAsync` throws it unchanged.

The update function must be synchronous: the native SDKs commit the transaction as soon as it returns, so an `async`
update function would commit only the writes made before its first `await`. `RunTransactionAsync` throws an
`ArgumentException` before the transaction starts when `TResult` is `Task`, `ValueTask` or `ValueTask<T>`, which the
compiler infers for an `async` lambda. If the update function returns a task through another `TResult`, such as
`object`, the transaction is aborted without committing and `RunTransactionAsync` throws that `ArgumentException`.
The code after the first `await` of such an update function still runs, outside the transaction: its writes are
silently discarded, and an exception it throws is never observed. Custom task-like types and awaitables such as
`ConfiguredTaskAwaitable` aren't detected, so don't return those either. Do asynchronous work before or after the
transaction.

`RunTransactionAsync` returns the value from the committed attempt as-is, preserving `DateTime.Kind` and `DateTimeOffset.Offset`. The result stays in .NET without conversion to a Firestore value. A lazily evaluated result, such as a LINQ query over
transactional reads, is enumerated only after the transaction has finished, as with the native SDKs, so materialize it
inside the update function, for example with `ToList()`, if it depends on the transaction.

### Writing dates

Firestore stores dates as instants. A `DateTimeOffset` always identifies one. A `DateTime` must have `DateTimeKind.Utc` or `DateTimeKind.Local` and is stored as its UTC instant; writing one with `DateTimeKind.Unspecified`, such as `default(DateTime)`, throws `ArgumentException`. Use `DateTime.SpecifyKind` to say which time zone such a value is in. Dates are read back in UTC.

### Reading numbers

Mapping a stored integer below −2⁵³ or above 2⁵³ to `double` can round the value. A `float` loses precision sooner. Use `long` for exact counters, including list elements and dictionary values.

Firestore stores whole numbers as 64-bit integers and fractional numbers as doubles. Reading a
document into a property of a numeric type (`byte`, `sbyte`, `short`, `ushort`, `int`, `uint`,
`long`, `ulong`, `float`, `double`, `decimal`, and their nullable forms) or an enum converts the
stored value with the same rules on both platforms:

- A fractional value read into an integral or enum property is truncated toward zero, as the
  native Android SDK does. A stored `2.7` gives `2`, `-2.7` gives `-2`, and `3.5` gives `3`.
- A value outside the property's range throws an `OverflowException` rather than silently
  wrapping to an unrelated number. As in the native Android SDK, a fractional value is range
  checked as stored, before it is truncated, so `255.5` doesn't fit a `byte` and `-0.5` doesn't
  fit a `uint`. For a `float` property, a double too large for a `float` throws rather than
  becoming infinity.
- A stored NaN or infinity read into an integral, enum or `decimal` property throws an
  `OverflowException`. `float` and `double` properties keep it.
- An enum is range checked against its underlying type, so a value that doesn't fit throws an
  `OverflowException`: `300` or `-1` for a `byte`-backed enum, `2147483648` for an `int`-backed
  one, and `-1` for a `uint`- or `ulong`-backed one. A value in that range that isn't a named
  member still converts, as with a cast in C#, and so does a combination of `[Flags]` members. A
  fractional value is range checked as stored and then truncated, as for integral properties, so
  `2.7` gives the member with value `2` and `255.5` doesn't fit a `byte`-backed enum. Nullable
  enums, enum list elements and enum dictionary values follow the same rules.
- `decimal` and `decimal?` properties are supported.

Numbers are the only values a typed read converts. A stored value whose type doesn't match the
property, list element, dictionary key or dictionary value it is read into throws an
`InvalidCastException` on both platforms. The message names the stored type, the target type and
the field. This follows the native Android SDK, with one difference: the native SDK reads an enum
from the text of a member name, while the plugin writes enums as numbers and reads them only from
numbers. For example, these throw:

- a number read into a `string`, and text read into a number or an enum
- a boolean read into a number, and a number read into a `bool`
- a number or text read into a `DateTime` or `DateTimeOffset`
- a map read into anything other than `object`, a dictionary or a model, such as a `string`, a
  number or a list
- an array read into anything other than `object` or a list, such as a `string`, a number, a
  dictionary or a model
- a field name or map key read into a dictionary whose key type can't hold text, such as `int`
- any value read into a `char`, because `char` isn't a Firestore type
- a `null` read into a model property of a non-nullable value type other than `DateTime` and
  `DateTimeOffset` (see [Usage](#usage))

Text reads into `string`, booleans into `bool`, numbers into numeric and enum types as described
above, timestamps into `DateTime` and `DateTimeOffset`, geo points into `GeoPoint`, references
into `IDocumentReference`, arrays into lists and maps into dictionaries or models.

```c#
public enum Level : byte { Low = 1, High = 2 }

// "quantity" and "level" hold 300 in Firestore
[FirestoreProperty("quantity")]
public byte Quantity { get; private set; } // throws OverflowException on read

[FirestoreProperty("level")]
public Level SkillLevel { get; private set; } // throws OverflowException on read

// "code" holds the number 123 in Firestore
[FirestoreProperty("code")]
public string Code { get; private set; } // throws InvalidCastException on read
```

Conversion happens when you read `snapshot.Data`, not when the snapshot arrives, so guard that
access inside snapshot listener callbacks if documents may hold values your model can't
represent.

Writing a `decimal` property is not supported on either platform and throws an
`ArgumentException`; store the value as a `double` or `long` instead.

### Further information

Take a look at the [documentation](https://github.com/AdamEssenmacher/GoogleApisForiOSComponents/blob/master/docs/Firebase/CloudFirestore/GettingStarted.md) for the AdamE.Firebase.iOS.CloudFirestore packages, because Plugin.Firebase's code is abstracted but still very similar.

Since code should be documenting itself you can also take a look at the following classes:
- [src/.../IFirebaseFirestore.cs](https://github.com/TobiasBuchholz/Plugin.Firebase/blob/master/src/Firestore/Shared/IFirebaseFirestore.cs)
- [src/.../ICollectionReference.cs](https://github.com/TobiasBuchholz/Plugin.Firebase/blob/master/src/Firestore/Shared/ICollectionReference.cs)
- [src/.../IDocumentReference.cs](https://github.com/TobiasBuchholz/Plugin.Firebase/blob/master/src/Firestore/Shared/IDocumentReference.cs)
- [src/.../IQuery.cs](https://github.com/TobiasBuchholz/Plugin.Firebase/blob/master/src/Firestore/Shared/IQuery.cs)
- [src/.../ITransaction.cs](https://github.com/TobiasBuchholz/Plugin.Firebase/blob/master/src/Firestore/Shared/ITransaction.cs)
- [src/.../IWriteBatch.cs](https://github.com/TobiasBuchholz/Plugin.Firebase/blob/master/src/Firestore/Shared/IWriteBatch.cs)
- [tests/.../FirestoreFixture.cs](https://github.com/TobiasBuchholz/Plugin.Firebase/blob/master/tests/Plugin.Firebase.IntegrationTests/Firestore/FirestoreFixture.cs)

## Next-release migration notes

On Android, `DateTime` and `DateTimeOffset` values now convert directly to and from the native Firestore `Timestamp` instead of going through `java.util.Date`, so they keep the microseconds that Firestore stores. The native SDKs drop anything smaller than a microsecond. These notes cover Android only; iOS precision is addressed separately.

- Writes keep microseconds. Previously Android truncated written dates to milliseconds.
- Reads keep microseconds, including `FieldValue.ServerTimestamp()` values and values written from iOS or a backend. Previously Android truncated them to milliseconds, so a value read back was earlier than the stored one.
- Query filter values and cursor values (`StartingAt`, `StartingAfter`, `EndingAt`, `EndingBefore`) are no longer truncated to milliseconds. A value read from a document now matches that document in `WhereEqualsTo`, and `StartingAfter` with the last value of a page no longer returns that document again. Equality filters against data that older Android builds wrote truncated to milliseconds can stop matching when the filter value has a sub-millisecond part; truncate the filter value to milliseconds while such data remains.
- `RunTransactionAsync<DateTime>` returns the `DateTime` on Android instead of throwing `InvalidCastException`, and date results of a transaction keep their full precision.

On iOS, `DateTime` and `DateTimeOffset` values now also convert directly to and from the native Firestore `Timestamp`, instead of going through `NSDate`. The `NSDate` conversion used a calendar that switches to Julian dates before 1582-10-15, while .NET and Firestore use the proleptic Gregorian calendar. It also went through a double, which cost precision.

- Dates before 1582-10-15 are stored at their exact instant. Previously iOS stored them up to ten days away from it: for example, 0001-03-01 two days early, 1000-01-01 five days late and 1582-10-04 ten days late.
- Dates from 1582-10-15 on are stored at the same instant as before, to within a microsecond. Older iOS builds stored about half of the values with whole milliseconds or microseconds 1 µs early, and a few values with sub-microsecond ticks 1 µs late. Values with whole seconds were stored exactly. Those builds converted query values the same way, so their queries still matched. Now `WhereEqualsTo`, and inclusive range bounds built from the original values, can miss rows that older iOS builds wrote. Query a range that starts 1 µs earlier, and also ends 1 µs later if the values had sub-microsecond ticks, or rewrite those rows.
- Reads of such dates return the stored instant. Previously iOS shifted them the other way: the smallest timestamp read as 0001-01-03, and some instants, such as 1500-03-10, threw `ArgumentOutOfRangeException`. Values that older iOS builds wrote before 1582-10-15 were stored shifted, so they now read back at the shifted instant they were stored at, which Android and other clients already read. Rewrite them if you need the original values.
- `DateTime.MinValue` with `DateTimeKind.Utc`, and `DateTimeOffset.MinValue`, can now be written on iOS. Previously the write failed with an "Invalid timestamp" exception from the native SDK.
- Reads return exactly the stored microsecond. Previously the `NSDate` conversion could move a value into the previous microsecond, so a value read from a document didn't always match that document in `WhereEqualsTo` or work as a `StartingAfter` cursor.
- Public iOS helpers in `Plugin.Firebase.Firestore.Platforms.iOS.Extensions`:
  - `NSObjectExtensions.ToNSObject` now returns a `Firebase.Core.Timestamp` for `DateTime` and `DateTimeOffset` values instead of an `NSDate`.
  - `DateExtensions.ToDateTimeOffset(Timestamp)` and `DateExtensions.ToDateTime(Timestamp)` return the exact instant described above, instead of the calendar-shifted value.
  - `NSObjectExtensions.ToObject` converts an `NSDate` from its seconds since the Unix epoch. An `NSDate` before `DateTimeOffset.MinValue` now throws `ArgumentOutOfRangeException`. This includes `NSDate.DistantPast`, which is 0001-01-01 in the Julian calendar and used to convert to `DateTimeOffset.MinValue`. Native Firestore reads return a `Timestamp`, never an `NSDate`, so this only affects an `NSDate` that you pass in yourself.

`null` entries in a stored array now read into typed list properties the same way on both platforms (see [Usage](#usage)). Compared with Plugin.Firebase.Firestore 4.0.0:

- On Android, a list of `string` keeps the `null` entry. Previously it became an empty string. A list of `int`, `long`, `float`, `double`, `decimal` or `bool` throws `ArgumentNullException` when you read `snapshot.Data`. Previously the entry became `0` or `false`.
- On iOS, `null` entries were dropped, so the list was shorter than the stored array and later entries moved to lower indexes: `["a", null, "b"]` read into an `IList<string>` gave two entries. They're now kept, so that list has three entries. A list of a non-nullable value type such as `IList<int>` throws `ArgumentNullException` when you read `snapshot.Data`. Previously `[1, null, 3]` gave `[1, 3]`.
- If a stored array can contain `null`, use a nullable element type such as `IList<int?>` for a list of a value type.

### Null fields in typed reads

A stored `null` now reads into a `[FirestoreProperty]` property the same way on both platforms (see [Usage](#usage)). Compared with Plugin.Firebase.Firestore 4.0.0:

- On Android, `null` replaces the property's initial value, such as `= new List<string>()`. Previously the property kept it. Now only a missing field does.
- A `null` read into a property of a non-nullable value type other than `DateTime` and `DateTimeOffset` throws `InvalidCastException` when you read `snapshot.Data`. This includes numbers, `bool`, enums, `char` and struct models. Previously Android kept the initial value and iOS set the default, such as `0` or `false`. Use a nullable type such as `int?` if the field can be `null`.
- On Android, a `null` read into a `DateTime` or `DateTimeOffset` property sets its default value. Previously the property kept its initial value.

### Null properties in iOS writes

On iOS, a null `[FirestoreProperty]` value of a model is now written as an explicit Firestore null, as on Android. Previously iOS left the field out. This also applies to models nested in other models and lists.

To preserve a stored `null` when reading a model, use a nullable property such as `DateTime?`. On both platforms, a stored `null` resets a non-nullable `DateTime` property to `default(DateTime)`. A missing field leaves the property's initial value unchanged.

- `SetDataAsync(model, SetOptions.Merge())`, and `SetData` with the same options on a batch or transaction, now replace a stored value with null when the model's property is null. Previously iOS kept the stored value. If you use a partially filled model as a patch, name the fields to write, or use a dictionary without the others:

```c#
// "note" holds "keep" in Firestore, and model.Note is null.
// Before: iOS kept "keep". Now: "note" becomes null on both platforms.
await document.SetDataAsync(model, SetOptions.Merge());

// Either of these keeps "note".
await document.SetDataAsync(model, SetOptions.MergeFields("name"));
await document.SetDataAsync(new Dictionary<object, object?> { { "name", model.Name } }, SetOptions.Merge());
```

- A model with a null property no longer matches a map that earlier iOS versions stored without that field, because Firestore compares whole maps. `FieldValue.ArrayRemove` leaves the old element in place without an error, and `FieldValue.ArrayUnion` adds a second one. `WhereEqualsTo`, `WhereArrayContains`, `WhereArrayContainsAny` and `WhereFieldIn` don't match it. `SetOptions.MergeFields` doesn't change this. Rewrite the affected documents, or pass a dictionary without the null fields to match the old maps. Maps written by Android already contained the nulls, so they now match on iOS too.

### Firestore exception migration

Firestore methods and snapshot listeners expose native Firebase failures as `CrossPlatformFirebaseFirestoreException` on both platforms. See [Error handling](#error-handling) for the exception and its native metadata.

- `CrossPlatformFirebaseFirestoreException` isn't available with Firestore 4.0.0, so keep your existing handlers until you upgrade.
- Update catches for native exceptions such as `Firebase.Firestore.FirebaseFirestoreException` or `Firebase.FirebaseException` on Android and `Foundation.NSErrorException` on iOS. Catch `CrossPlatformFirebaseFirestoreException` and read `InnerException` if you need the original native exception. Existing catches for `Plugin.Firebase.Core.Exceptions.FirebaseException` still match, including for the iOS methods `GetDocumentSnapshotAsync`, `GetDocumentsAsync`, and `AddDocumentAsync`, which previously reported only the localized description.
- `ITransaction.GetDocument` throws `CrossPlatformFirebaseFirestoreException` instead of `FirebaseFirestoreException` (Android) or a `FirebaseException` without the native error (iOS).
- `RunTransactionAsync` throws `CrossPlatformFirebaseFirestoreException` when the native SDK fails the transaction, for example when the backend rejects the commit, or when the update function lets a failed `ITransaction.GetDocument` propagate. Previously this was `FirebaseFirestoreException` on Android, and `NSErrorException` or a `FirebaseException` wrapping the read failure on iOS.
- On Android, `RunTransactionAsync` throws `FirebaseException` with the original exception as `InnerException` when the update function throws, as on iOS. Previously it threw the native task's `Java.Lang.RuntimeException`.
- The `onError` callback of `AddSnapshotListener` receives `CrossPlatformFirebaseFirestoreException`. Previously it received a `FirebaseException` built from the localized description on iOS, a `FirebaseException` with the native exception as `InnerException` for Android document listeners, and the native `Firebase.FirebaseException` for Android query listeners.
- On Android, Java exceptions that aren't Firebase exceptions, such as a `Java.Lang.IllegalArgumentException` for an invalid field path, now surface from these calls as `CrossPlatformFirebaseFirestoreException` with the Java exception as `InnerException`. A `catch` for the Java type no longer matches. That includes synchronous members, such as the query builders and the write methods of `IWriteBatch` and `ITransaction`. When the update function lets such an exception from an `ITransaction` member propagate, `RunTransactionAsync` throws it unchanged, instead of a `FirebaseException` with the Java exception as `InnerException`.
- Some methods now report an exception that the native SDK throws synchronously through the returned `Task`, instead of throwing it before the `Task` is returned. Examples are an `IllegalStateException` on Android after `TerminateAsync`, or an Objective-C exception on iOS. This applies to `IWriteBatch.CommitAsync`, `WaitForPendingWritesAsync`, `DisableNetworkAsync`, `EnableNetworkAsync`, `ClearPersistenceAsync` and `TerminateAsync` on both platforms, to `IDocumentReference.SetDataAsync`, `UpdateDataAsync` and `DeleteDocumentAsync` on iOS, and to `IDocumentReference.GetDocumentSnapshotAsync` on Android. Await the task to catch the failure. On Android, even callers that already await `GetDocumentSnapshotAsync` must catch `CrossPlatformFirebaseFirestoreException` instead of `Java.Lang.IllegalStateException` after termination. The Java exception is available through `InnerException`. On iOS an Objective-C exception isn't an `NSError`, so its type doesn't change.

On iOS, `RunTransactionAsync` now also retries the transaction after a retryable Firestore error raised inside the update function, when the update function lets it propagate. An example is `ABORTED` from an `ITransaction.GetDocument` that finds the document changed since an earlier read in the same transaction. iOS already re-ran the update function after a retryable commit failure, such as contention with another write; now the native SDK's retry rules decide for errors raised inside the update function too, as they already do on Android. Previously iOS never retried the transaction after such an error. Make sure the update function doesn't change state outside the transaction.

### Unspecified date migration

Writing a `DateTime` whose `Kind` is `DateTimeKind.Unspecified` now throws `ArgumentException` on both platforms. Such a value could be UTC or local time, and the platforms disagreed: Android stored it as local time and iOS stored it as UTC, so the same value became a different instant on each platform unless the device ran in UTC. `Utc` and `Local` values are still stored as their UTC instant, and `DateTimeOffset` values are unaffected.

- The check applies wherever Firestore converts a value: `SetDataAsync` with or without `SetOptions`, `UpdateDataAsync`, batch and transaction writes, `IFirestoreObject` properties, list elements, `FieldValue.ArrayUnion` and `FieldValue.ArrayRemove` elements, query filter values and cursor values.
- In a transaction, `ITransaction.SetData` and `UpdateData` throw inside the update function, so `RunTransactionAsync` fails as it does for any exception thrown there: nothing is committed, and the `ArgumentException` is the `InnerException` of the exception it throws rather than the exception itself.
- `default(DateTime)` and `DateTime.MinValue` are Unspecified, so a `DateTime` property that was never set now throws. Set it, or make the property `DateTime?` or `DateTimeOffset?` if "not set" should be stored and read back as null.
- Typed reads into `DateTime?`, in models and in typed dictionaries such as `Dictionary<string, DateTime?>`, now return a UTC `DateTime`. Previously they threw, because a `DateTimeOffset` came back.
- Common sources of Unspecified values:
  - `new DateTime(...)` without a kind, and `DateTime.Parse` of a string without an offset.
  - `DateTimeOffset.DateTime`, which drops the offset. Use `DateTimeOffset.UtcDateTime` instead.
  - A stored `null` resets a `DateTime` property to `default(DateTime)`, so writing the model back throws. The same happens if the field is missing and the property still has its default value.
  - UI controls: .NET MAUI `DatePicker.Date` can be Unspecified.
- `DateTime` values read from Firestore are `Utc`, so writing them back is unaffected.

Say which time zone the value is in, or use `DateTimeOffset`. `DateTimeKind.Utc` keeps the instant iOS stored before, and `DateTimeKind.Local` keeps the one Android stored:

```c#
var dueDate = DateTime.Parse("2026-01-01T09:00:00"); // Kind is Unspecified

// Before: stored as 09:00 UTC on iOS and 09:00 device time on Android. Now: throws ArgumentException.
await document.SetDataAsync(("due", dueDate));

// Either of these works on both platforms.
await document.SetDataAsync(("due", DateTime.SpecifyKind(dueDate, DateTimeKind.Local)));
await document.SetDataAsync(("due", new DateTimeOffset(dueDate, TimeSpan.FromHours(-5))));
```

### Map key migration

A dictionary key that isn't a string now throws `ArgumentException` on both platforms, in every write, query filter value and cursor value, and at every depth. The only exception is a `FieldPath` as a top-level key of an update (see [Updating fields](#updating-fields)). Previously Android, and iOS for nested maps, converted such keys with `ToString()`, so `1` became the field `1` and a `FieldPath` became a field named `Plugin.Firebase.Firestore.FieldPath`. On iOS, top-level keys such as an `int` or an enum failed inside the native SDK.

- Convert the key yourself. For keys such as numbers and enums, `ToString()` gives the field name that earlier versions stored, so existing data still matches.
- Nest dictionaries instead of using a `FieldPath` in a set. Keys of a set aren't split on dots.
- On iOS, top-level native keys were passed through: `NSString`, and `Firebase.CloudFirestore.FieldPath` in updates. Use a `string` or `Plugin.Firebase.Firestore.FieldPath` instead.
- In a transaction, `RunTransactionAsync` throws a `FirebaseException` with the `ArgumentException` as `InnerException`, and nothing is committed.

```c#
// Before: wrote a field named "1" on Android. Now: throws ArgumentException.
await document.SetDataAsync(new Dictionary<object, object?> { { 1, "a" } });

// Works on both platforms.
await document.SetDataAsync(new Dictionary<object, object?> { { 1.ToString(), "a" } });
```

### Transaction result migration

`RunTransactionAsync` returns the update function’s result directly on both platforms. Earlier releases converted it through the native SDK.

- The result is the same instance that the update function returned, so dates keep their `DateTime.Kind` and `DateTimeOffset.Offset`. It's no longer deep-copied or normalized through `NSNumber`, `java.lang.Integer` and the other native types. For example, `RunTransactionAsync<object>(_ => 5)` used to return the number as read back from the native value, `RunTransactionAsync<object>(_ => DateTime.UtcNow)` returned a `DateTimeOffset`, and an `IFirestoreObject` came back as a new instance without its `[FirestoreDocumentId]` value.
- Results that the conversion couldn't handle now work. A `DateTime` or array `TResult` used to throw after the writes had been committed. Results such as records, tuples or `HashSet<T>` made the conversion fail inside the update function, which aborted the transaction on Android; on iOS the writes were committed and `RunTransactionAsync` threw afterwards.
- A lazily evaluated result, such as a LINQ query, is returned as-is too, so it's enumerated only after the transaction has finished. Materialize it inside the update function, for example with `ToList()`, if it reads from the transaction.
- An `async` update function, or one that returns a task through an `object` result, now makes `RunTransactionAsync` throw `ArgumentException` without committing (see [Error handling](#error-handling)). Previously the conversion failed on the task inside the update function. On Android that aborted the transaction, and `RunTransactionAsync` threw the native task's `Java.Lang.RuntimeException`. On iOS the failure didn't abort the transaction, so the writes made before the first `await` were committed, and `RunTransactionAsync` then threw a `FirebaseException` carrying the conversion error's message.
- On Android, `Plugin.Firebase.Firestore.Platforms.Android.TransactionFunction<TResult>` is now internal. It was an implementation detail of `RunTransactionAsync`; call `RunTransactionAsync` instead.

### Settings and snapshot data migration

- `FirestoreSettings` now requires a `host`. To use the default backend, leave `CrossFirebaseFirestore.Current.Settings` alone. Previously `new FirestoreSettings()` compiled, but assigning it to `Settings` failed because the native SDKs don't accept a null host.
- Reading `snapshot.Data` again now returns the same instance for a class model. Previously each read created a new object, so changes you made to one weren't visible in the next (see [Usage](#usage)).
- Query snapshots now keep the document snapshots they return from `Documents`, `DocumentChanges` and `GetDocumentChanges(...)`. Previously each enumeration wrapped the documents again. On Android this holds native references for as long as the query snapshot is reachable, so page large queries (see [Usage](#usage)).

### Numeric write migration

Numeric writes follow one set of rules on both platforms (see [Writing numbers](#writing-numbers)):

- `byte`, `sbyte`, `ushort`, `uint` and `ulong` values, and `short` values on Android, can now be written. Previously they were rejected on at least one platform or write path.
- `decimal` and `char` writes throw `ArgumentException` with a message that says how to convert the value. Previously the failure depended on the platform and write path; on Android a `char` model property or dictionary value failed inside the native SDK with a Java `IllegalArgumentException`.
- `ulong` values and `ulong`-backed enums above `long.MaxValue` throw `ArgumentException` instead of wrapping or failing inside the native SDK.
- The public `ToJavaObject` (Android) and `ToNSObject` (iOS) extension methods return a `Java.Lang.Long` or `Java.Lang.Double`, or an int64 or double `NSNumber`, for every number. Previously they returned a value of the source width, such as a `Java.Lang.Integer`.
- On Android, enums in update data, lists, array unions and query operands were converted with wrapping casts: a `uint`-backed enum above `int.MaxValue` became a negative number, and `byte`-, `sbyte`-, `short`- and `ushort`-backed enums failed. They now keep their actual value.
- On iOS, `sbyte`-backed enums were stored as booleans. They are now stored as integers.

Because of the last two changes, anything that compares those enum values with documents that earlier versions wrote with the wrapped or boolean value stops matching them: `WhereEqualsTo`, `WhereFieldIn`, `WhereArrayContains` and `WhereArrayContainsAny` filters, range filters such as `WhereGreaterThan`, and cursors such as `StartingAt`. `FieldValue.ArrayRemove` won't remove the old elements, and `OrderBy` places the old values elsewhere in the order, because wrapped values are negative and booleans sort before all numbers. Rewrite the affected documents if you query, order or remove on those fields.

Typed reads of numbers now follow the same rules on both platforms (see [Usage](#usage)). Compared
with Plugin.Firebase.Firestore 4.0.0:

- On iOS, a value outside the range of an integral property wrapped silently, so a stored `300`
  read into a `byte` gave `44`. It now throws `OverflowException`. `decimal` properties, which
  were left at `0` (`null` for `decimal?`), now read the stored value.
- On Android, `int` and `int?` properties and `IList<int>` and `IList<long>` elements rounded
  fractional values (`Convert.ToInt32`, `Convert.ToInt64`), so `2.5` gave `2` and `3.5` gave
  `4`. They now truncate, so `3.5` gives `3`.
- A fractional value read into any integral or enum property truncates toward zero on both
  platforms, after a range check on the stored value. On iOS, a value just outside the range,
  like `255.5` for a `byte`, read as `255`; it now throws `OverflowException`. On Android, a
  fractional value read into an integral property other than `int` threw `ArgumentException`;
  it now converts.
- Enum properties are range checked against their underlying type on both platforms, so a value
  that doesn't fit throws `OverflowException`. Before, iOS wrapped it silently, so a stored `300`
  read into a `byte`-backed enum gave `(Level) 44`. Android threw `ArgumentException` for enums
  that aren't `long`-backed, whether in a model property, a list or a dictionary; values in range
  now read.
- Android wrote `uint`-backed enum values above `int.MaxValue`, and `ulong`-backed values above
  `long.MaxValue`, as negative numbers when they went through update, list, query or
  transaction-result writes. Those stored values now throw `OverflowException` when read into
  the enum on either platform, including on iOS, where they previously wrapped back to the
  original member.
- To recover a wrapped value, read the document as a `Dictionary<string, object>` to get the
  stored `long`. For a `uint`-backed enum, recover the value with `unchecked((uint) value)` and
  write it back as a Firestore integer (for example, as `(long) unchecked((uint) value)`). For a
  `ulong`-backed enum, `unchecked((ulong) value)` recovers a value above `long.MaxValue`. Firestore
  integers are signed 64-bit, and the plugin rejects writes of `ulong` values above that limit.
  To preserve the exact value, store it in another form, such as an invariant-culture decimal
  string, and update the app to read that form and convert it to the enum.
- If a list contains wrapped values, rewrite the entire field. `FieldValue.ArrayUnion` adds the
  corrected element alongside the wrapped one, and `FieldValue.ArrayRemove` with the corrected
  value leaves the wrapped element in place.
- A stored NaN or infinity read into an integral, enum or `decimal` property throws
  `OverflowException`, and so does a double too large for a `float` property.
- On iOS, `char` properties read the stored number through a byte, so values above 255 wrapped.
  `char` isn't a Firestore type, so reading any value into a `char` now throws
  `InvalidCastException` on both platforms.

Typed reads no longer convert between types other than numbers (see [Usage](#usage)). A value of
the wrong type now throws `InvalidCastException` on both platforms, in model properties, list
elements, and dictionary keys and values. Compared with Plugin.Firebase.Firestore 4.0.0:

- On iOS, a number read into a `string` gave `null`, and a number read into a `DateTime` or another
  type that isn't numeric gave the type's default value. Booleans and numbers converted into each
  other, so `true` read into an `int` gave `1`, and a number read into a `bool` gave `true` or
  `false`. These now throw.
- On iOS, other mismatches, such as text read into an `int` or an enum, or a timestamp read into a
  `string`, threw `ArgumentException`. They now throw `InvalidCastException`.
- On Android, a value of the wrong type usually threw `ArgumentException`, which is now
  `InvalidCastException`. A few reads converted instead, using the device culture: `int`, `int?`
  and `float` properties parsed text and read booleans as `1` and `0`, and elements of `string`,
  `int`, `long`, `float`, `double`, `decimal` and `bool` lists were converted with
  `Convert.ToString`, `Convert.ToInt32` and so on. These now throw.
- On both platforms, a map read into a number, `bool`, enum, `char`, `DateTime` or
  `DateTimeOffset` gave the type's default value, and into a `List<T>` it gave an empty list. Into
  a `string`, an interface such as `IList<T>`, an array or a `GeoPoint` it threw
  `MissingMethodException`. An array read into a single value, a model or a dictionary threw an
  exception that didn't name the mismatch. These now throw `InvalidCastException`.
- The same check applies to the type a whole document is read as, for example with
  `GetDocumentSnapshotAsync<T>`. A document that exists reads into `object`, a dictionary or a
  model. Any other `T` now throws `InvalidCastException` when `Data` is read. Previously `int` gave
  `0` and `List<string>` gave an empty list. A missing document still gives the default value of
  `T` (#784). A struct, or a class that implements `IEnumerable`, is a model when it implements
  `IFirestoreObject` or has properties with the Firestore attributes. That holds for a whole
  document and for a map read into a property, so such a type that read before still reads. A
  nullable struct needs `IFirestoreObject`.
- Earlier iOS versions stored the values of `sbyte`-backed enums as booleans, so every
  value other than `0` read back as `1`. Reading such a field into the enum now throws
  `InvalidCastException`. Rewrite the affected fields with this release, which stores the actual
  value (#747).
- Unreleased builds of the `development` branch briefly converted these values on Android with
  `Convert.ChangeType`: any value read into a `string` became text, and text read into a number,
  `bool`, `char` or `DateTime` was parsed. No release did this.

If your documents hold values of mixed types, read them into a property of type `object`, or as
`Dictionary<string, object>`, and convert them yourself.

## Release notes
- Version 3.1.3
  - Added the handling of a FieldValue into a Hashmap correctly + Prevent crashing when a list on the server has a null as an entry (PR #437)
- Version 3.1.2
  - Using AdamE.Firebase.iOS.* minimum version 11
  - Use JavaObject constructor instead of addding individual items
- Version 3.1.1
  - ToNSObject and ToJavaObject handle null inputs (PR #352)
  - Fixing IWriteBatch.UpdateData issue where .NET objects were not being converted to NSObjects (PR #351)
- Version 3.1.0
  - Update to .net8
- Version 3.0.0
  - Swapped Xamarin.Firebase.iOS.Firestore (native SDK 8.10.0) for AdamE.Firebase.iOS.Firestore (native SDK 10.24.0)
- Version 2.0.7
  - Fixed missing DateTime in firestore (PR #280)
  - Fix simple number arrays on firestore android (issue #276)
- Version 2.0.6
  - Support int properties on IFirestoreObjects on Android (PR #247)
  - Firestore plugin converts NSNumbers to nullable .NET types (e.g. float?, int?, long?) (PR #250)
- Version 2.0.5
  - Bumped up Xamarin.Firebase.Firestore package to version 124.8.1.1
- Version 2.0.4
  - Firestore CollectionReference inherits Query (PR #205)
  - Adding GetCollectionGroup to FirebaseFirestore (PR #207)
  - Adding synchronous versions of WriteBatch.Commit() (PR #208)
  - Added the Parent property to CollectionReference. (PR #209)
- Version 2.0.3
  - Use `Debug.WriteLine()` in object extensions (issue #174)
- Version 2.0.2
  - re-add tohashmap extension for firestore setdataasync method when data is a dictionary of objects
  - fix firestore setdataasync for ios
- Version 2.0.1
  - Remove unnecessary UseMaui property from csproj files
  - Readd net6.0 tfm
