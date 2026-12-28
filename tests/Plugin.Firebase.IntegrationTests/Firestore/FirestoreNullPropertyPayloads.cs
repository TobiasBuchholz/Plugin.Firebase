using JetBrains.Annotations;
using Plugin.Firebase.Firestore;

namespace Plugin.Firebase.IntegrationTests.Firestore;

// Properties with initial values, to tell a stored null from a missing field.
[Preserve(AllMembers = true)]
internal sealed class InitialValuesDocument : IFirestoreObject
{
    public const string TagsField = "tags";
    public const string NameField = "name";
    public const string RankField = "rank";
    public const string CountField = "count";
    public const string ChildField = "child";

    [FirestoreProperty(TagsField)]
    public IList<string>? Tags { get; [UsedImplicitly] private set; } = new List<string>();

    [FirestoreProperty(NameField)]
    public string? Name { get; [UsedImplicitly] private set; } = "initial";

    [FirestoreProperty(RankField)]
    public int? Rank { get; [UsedImplicitly] private set; } = 3;

    [FirestoreProperty(CountField)]
    public int Count { get; [UsedImplicitly] private set; } = 5;

    [FirestoreProperty(ChildField)]
    public ValueDocument<string>? Child { get; [UsedImplicitly] private set; } = new();
}

[Preserve(AllMembers = true)]
internal sealed class InitialDatesDocument : IFirestoreObject
{
    public const string OffsetField = "offset";
    public const string DateField = "date";
    public const string NullableOffsetField = "nullable_offset";
    public const string NestedField = "nested";

    [FirestoreProperty(OffsetField)]
    public DateTimeOffset Offset { get; [UsedImplicitly] private set; } = DateTimeOffset.UnixEpoch;

    [FirestoreProperty(DateField)]
    public DateTime Date { get; [UsedImplicitly] private set; } = DateTime.UnixEpoch;

    [FirestoreProperty(NullableOffsetField)]
    public DateTimeOffset? NullableOffset { get; [UsedImplicitly] private set; } = DateTimeOffset.UnixEpoch;

    [FirestoreProperty(NestedField)]
    public ValueDocument<DateTimeOffset>? Nested { get; [UsedImplicitly] private set; }
}