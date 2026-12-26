using System.Collections;
using JetBrains.Annotations;
using Plugin.Firebase.Firestore;

namespace Plugin.Firebase.IntegrationTests.Firestore;

// A model that is a struct, read from a map into a property of another model.
[Preserve(AllMembers = true)]
internal struct NestedAddress : IFirestoreObject
{
    public const string CityField = "city";

    [FirestoreProperty(CityField)]
    public string? City { get; [UsedImplicitly] private set; }
}

// A struct that maps Firestore fields without implementing IFirestoreObject, read from a whole document.
[Preserve(AllMembers = true)]
internal struct AttributedCounter
{
    public const string CountField = "count";

    [FirestoreDocumentId]
    public string? Id { get; [UsedImplicitly] private set; }

    [FirestoreProperty(CountField)]
    public long Count { get; [UsedImplicitly] private set; }
}

// The same struct read from a map into a property of a model.
[Preserve(AllMembers = true)]
internal sealed class AttributedStructDocument : IFirestoreObject
{
    public const string CounterField = "counter";

    [FirestoreProperty(CounterField)]
    public AttributedCounter Counter { get; [UsedImplicitly] private set; }
}

[Preserve(AllMembers = true)]
internal sealed class StructModelsDocument : IFirestoreObject
{
    [FirestoreProperty("home")]
    public NestedAddress? Home { get; [UsedImplicitly] private set; }

    [FirestoreProperty("work")]
    public NestedAddress Work { get; [UsedImplicitly] private set; }
}

// A model that also implements IEnumerable, which a map still reads into.
[Preserve(AllMembers = true)]
internal sealed class EnumerableModel : IFirestoreObject, IEnumerable<string>
{
    [FirestoreProperty("name")]
    public string? Name { get; [UsedImplicitly] private set; }

    public IEnumerator<string> GetEnumerator()
    {
        return Enumerable.Empty<string>().GetEnumerator();
    }

    IEnumerator IEnumerable.GetEnumerator()
    {
        return GetEnumerator();
    }
}

[Preserve(AllMembers = true)]
internal sealed class EnumerableModelDocument : IFirestoreObject
{
    [FirestoreProperty("team")]
    public EnumerableModel? Team { get; [UsedImplicitly] private set; }
}