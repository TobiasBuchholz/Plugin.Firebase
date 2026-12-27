using System.Globalization;
using Plugin.Firebase.Firestore;

namespace Plugin.Firebase.IntegrationTests.Firestore;

// Like the native Android SDK, a typed read only converts between numeric types. Any other mismatch
// between the stored value and the target type throws InvalidCastException on both platforms,
// instead of converting text or leaving the property at its default value. Every case writes a
// document of its own, so each one is asserted independently.
public sealed partial class FirestoreFixture
{
    [Theory]
    [InlineData(123L)]
    [InlineData(2.5)]
    public async Task throws_when_a_number_is_read_into_a_string_property(object stored)
    {
        // iOS used to leave the property null, and Android turned the number into text.
        await AssertTypeMismatchAsync<ValueDocument<string>>($"number-to-string-{Invariant(stored)}", stored);
    }

    [Fact]
    public async Task throws_when_a_bool_is_read_into_a_string_property()
    {
        await AssertTypeMismatchAsync<ValueDocument<string>>("bool-to-string", true);
    }

    [Fact]
    public async Task throws_when_text_is_read_into_an_int_property()
    {
        await AssertTypeMismatchAsync<ValueDocument<int>>("text-to-int", "123");
    }

    [Theory]
    [InlineData("2")]
    [InlineData("High")]
    public async Task throws_when_text_is_read_into_an_enum_property(string stored)
    {
        await AssertTypeMismatchAsync<ValueDocument<NumericRating>>($"text-to-enum-{stored}", stored);
    }

    [Fact]
    public async Task throws_when_a_bool_is_read_into_an_int_property()
    {
        await AssertTypeMismatchAsync<ValueDocument<int>>("bool-to-int", true);
    }

    [Theory]
    [InlineData(1L)]
    [InlineData(0L)]
    public async Task throws_when_a_number_is_read_into_a_bool_property(long stored)
    {
        await AssertTypeMismatchAsync<ValueDocument<bool>>($"number-to-bool-{Invariant(stored)}", stored);
    }

    [Fact]
    public async Task throws_when_a_number_is_read_into_a_datetime_property()
    {
        // milliseconds since the Unix epoch, a common way to store a date as a number
        await AssertTypeMismatchAsync<ValueDocument<DateTime>>("number-to-datetime", 1767225600000L);
    }

    [Fact]
    public async Task throws_when_text_is_read_into_a_datetime_property()
    {
        await AssertTypeMismatchAsync<ValueDocument<DateTime>>("text-to-datetime", "2026-01-01T00:00:00Z");
    }

    [Theory]
    [InlineData(65L)]
    [InlineData(70000L)]
    [InlineData(65.5)]
    public async Task throws_when_a_number_is_read_into_a_char_property(object stored)
    {
        // char isn't a Firestore type, so no value reads into one, whether or not it fits.
        await AssertTypeMismatchAsync<ValueDocument<char>>($"number-to-char-{Invariant(stored)}", stored);
    }

    [Fact]
    public async Task throws_when_text_is_read_into_a_char_property()
    {
        await AssertTypeMismatchAsync<ValueDocument<char>>("text-to-char", "A");
    }

    [Fact]
    public async Task throws_when_a_map_is_read_into_an_int_property()
    {
        // without the check the property was left at 0
        await AssertTypeMismatchAsync<ValueDocument<int>>(
            "map-to-int",
            new Dictionary<string, object> { { "count", 1L } });
    }

    [Fact]
    public async Task throws_when_a_map_is_read_into_a_list_property()
    {
        // without the check a List<T> property was left empty
        await AssertTypeMismatchAsync<ValueDocument<List<string>>>(
            "map-to-list",
            new Dictionary<string, object> { { "first", "a" } });
    }

    [Fact]
    public async Task throws_when_an_array_is_read_into_a_string_property()
    {
        await AssertTypeMismatchAsync<ValueDocument<string>>("array-to-string", new[] { "a", "b" });
    }

    [Fact]
    public async Task throws_when_an_array_is_read_into_a_model_property()
    {
        await AssertTypeMismatchAsync<ValueDocument<CultureConversionDocument>>("array-to-model", new[] { "a", "b" });
    }

    [Fact]
    public async Task throws_when_field_names_are_read_into_int_dictionary_keys()
    {
        // Firestore field names and map keys are always text
        await AssertTypeMismatchAsync<Dictionary<int, string>>("text-to-int-dictionary-key", "a");
    }

    [Fact]
    public async Task throws_when_a_number_is_read_into_a_string_dictionary_value()
    {
        await AssertTypeMismatchAsync<Dictionary<string, string>>("number-to-string-dictionary", 123L);
    }

    [Fact]
    public async Task throws_when_text_is_read_into_an_int_dictionary_value()
    {
        await AssertTypeMismatchAsync<Dictionary<string, int>>("text-to-int-dictionary", "123");
    }

    [Fact]
    public async Task throws_when_numbers_are_read_into_a_string_list()
    {
        await AssertTypeMismatchAsync<ValueDocument<IList<string>>>("numbers-to-string-list", new[] { 1L, 2L });
    }

    [Fact]
    public async Task throws_when_a_document_is_read_as_a_number()
    {
        // without the check this returned 0
        await AssertDocumentTargetMismatchAsync<int>("document-to-int");
    }

    [Fact]
    public async Task throws_when_a_document_is_read_as_a_nullable_number()
    {
        // without the check Android failed to create the target and iOS returned null
        await AssertDocumentTargetMismatchAsync<int?>("document-to-nullable-int");
    }

    [Fact]
    public async Task throws_when_a_document_is_read_as_a_list()
    {
        // without the check this returned an empty list
        await AssertDocumentTargetMismatchAsync<List<string>>("document-to-list");
    }

    [Fact]
    public async Task returns_default_when_a_missing_document_is_read_as_a_number_or_a_list()
    {
        var sut = CrossFirebaseFirestore.Current;
        var document = GetTestingDocument(sut, "type-mismatch-missing-document");

        var number = await document.GetDocumentSnapshotAsync<int>();
        var list = await document.GetDocumentSnapshotAsync<List<string>>();

        // there is nothing to convert, so the target type isn't checked
        Assert.Equal(0, number.Data);
        Assert.Null(list.Data);
    }

    [Fact]
    public async Task reads_a_document_as_a_struct_with_firestore_properties()
    {
        var sut = CrossFirebaseFirestore.Current;
        var document = GetTestingDocument(sut, "document-to-attributed-struct");
        await document.SetDataAsync(new Dictionary<object, object?> {
            { AttributedCounter.CountField, 7L }
        });

        var data = (await document.GetDocumentSnapshotAsync<AttributedCounter>()).Data;

        // a struct without IFirestoreObject has always read this way, so the target check lets it through
        Assert.Equal(7L, data.Count);
        Assert.Equal(document.Id, data.Id);
    }

    private async Task AssertDocumentTargetMismatchAsync<T>(string name)
    {
        var document = GetTestingDocument(CrossFirebaseFirestore.Current, $"type-mismatch-{name}");
        await document.SetDataAsync(new Dictionary<object, object?> {
            { "count", 7L }
        });

        var snapshot = await document.GetDocumentSnapshotAsync<T>();

        var exception = Assert.Throws<InvalidCastException>(() => _ = snapshot.Data);
        Assert.Contains("a document", exception.Message);
    }

    private async Task AssertTypeMismatchAsync<T>(string name, object? stored)
    {
        var document = GetTestingDocument(CrossFirebaseFirestore.Current, $"type-mismatch-{name}");
        await document.SetDataAsync(new Dictionary<object, object?> {
            { ValueDocument.Field, stored }
        });

        var snapshot = await document.GetDocumentSnapshotAsync<T>();

        var exception = Assert.Throws<InvalidCastException>(() => _ = snapshot.Data);
        // the message names the field, so the value can be found in the document
        Assert.Contains($"'{ValueDocument.Field}'", exception.Message);
    }

    private static string Invariant(object stored)
    {
        return Convert.ToString(stored, CultureInfo.InvariantCulture)!;
    }
}