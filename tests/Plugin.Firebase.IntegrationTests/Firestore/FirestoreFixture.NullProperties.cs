using Plugin.Firebase.Firestore;

namespace Plugin.Firebase.IntegrationTests.Firestore;

// A stored null replaces the initial value of a nullable property and throws for a non-nullable value type, except
// for dates. Only a missing field keeps the initial value.
public sealed partial class FirestoreFixture
{
    [Fact]
    public async Task replaces_initial_property_values_with_stored_nulls()
    {
        var document = GetTestingDocument(CrossFirebaseFirestore.Current, "null-properties");
        await document.SetDataAsync(new Dictionary<object, object?> {
            { InitialValuesDocument.TagsField, null },
            { InitialValuesDocument.NameField, null },
            { InitialValuesDocument.RankField, null },
            { InitialValuesDocument.ChildField, null }
        });

        var data = (await document.GetDocumentSnapshotAsync<InitialValuesDocument>()).Data!;

        Assert.Null(data.Tags);
        Assert.Null(data.Name);
        Assert.Null(data.Rank);
        Assert.Null(data.Child);
    }

    [Fact]
    public async Task keeps_initial_property_values_for_missing_fields()
    {
        var document = GetTestingDocument(CrossFirebaseFirestore.Current, "missing-properties");
        await document.SetDataAsync(new Dictionary<object, object?> {
            { "unrelated", 1L }
        });

        var data = (await document.GetDocumentSnapshotAsync<InitialValuesDocument>()).Data!;

        Assert.Empty(data.Tags!);
        Assert.Equal("initial", data.Name);
        Assert.Equal(3, data.Rank);
        Assert.Equal(5, data.Count);
        Assert.NotNull(data.Child);
    }

    [Fact]
    public async Task throws_when_null_is_read_into_a_non_nullable_value_type_property()
    {
        await AssertTypeMismatchAsync<ValueDocument<int>>("null-to-int", null);
        await AssertTypeMismatchAsync<ValueDocument<double>>("null-to-double", null);
        await AssertTypeMismatchAsync<ValueDocument<bool>>("null-to-bool", null);
        await AssertTypeMismatchAsync<ValueDocument<char>>("null-to-char", null);
        await AssertTypeMismatchAsync<ValueDocument<NumericRating>>("null-to-enum", null);
        await AssertTypeMismatchAsync<ValueDocument<NestedAddress>>("null-to-struct-model", null);
    }

    [Fact]
    public async Task throws_when_null_is_read_into_a_non_nullable_property_of_a_nested_model()
    {
        var nested = new Dictionary<string, object?> { { ValueDocument.Field, null } };

        await AssertTypeMismatchAsync<ValueDocument<ValueDocument<int>>>("null-in-model", nested);
        await AssertTypeMismatchAsync<ValueDocument<IList<ValueDocument<int>>>>("null-in-model-list", new[] { nested });
        await AssertTypeMismatchAsync<ValueDocument<Dictionary<string, ValueDocument<int>>>>(
            "null-in-model-dictionary",
            new Dictionary<string, object?> { { "first", nested } });
    }

    [Fact]
    public async Task reads_stored_nulls_into_date_properties_as_default()
    {
        var document = GetTestingDocument(CrossFirebaseFirestore.Current, "null-dates");
        await document.SetDataAsync(CreateDates(null));

        AssertDefaultDates((await document.GetDocumentSnapshotAsync<InitialDatesDocument>()).Data!);
    }

    [Fact]
    public async Task reads_pending_server_timestamps_into_date_properties_as_default()
    {
        var firestore = CrossFirebaseFirestore.Current;
        var document = GetTestingDocument(firestore, "pending-dates");

        await firestore.DisableNetworkAsync();
        var writeTask = document.SetDataAsync(CreateDates(FieldValue.ServerTimestamp()));

        try {
            var snapshot = await document.GetDocumentSnapshotAsync<InitialDatesDocument>(Source.Cache);

            Assert.True(snapshot.Metadata.HasPendingWrites);
            AssertDefaultDates(snapshot.Data!);
        }
        finally {
            await firestore.EnableNetworkAsync();
            await writeTask.WaitForTestAsync(
                IntegrationTestTimeouts.LongCallback,
                "pending server timestamp write flush");
        }
    }

    private static Dictionary<object, object?> CreateDates(object? value)
    {
        return new Dictionary<object, object?> {
            { InitialDatesDocument.OffsetField, value },
            { InitialDatesDocument.DateField, value },
            { InitialDatesDocument.NullableOffsetField, value },
            { InitialDatesDocument.NestedField, new Dictionary<string, object?> { { ValueDocument.Field, value } } }
        };
    }

    private static void AssertDefaultDates(InitialDatesDocument data)
    {
        Assert.Equal(default, data.Offset);
        Assert.Equal(default, data.Date);
        Assert.Null(data.NullableOffset);
        Assert.Equal(default, data.Nested!.Value);
    }
}