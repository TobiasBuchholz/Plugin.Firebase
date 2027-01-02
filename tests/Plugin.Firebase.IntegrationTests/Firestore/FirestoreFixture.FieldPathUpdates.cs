using Plugin.Firebase.Core.Exceptions;
using Plugin.Firebase.Firestore;

namespace Plugin.Firebase.IntegrationTests.Firestore;

public sealed partial class FirestoreFixture
{
    // Only a FieldPath can address this map key, because string keys are split on dots.
    private const string DottedField = "a@b.com";

    [Fact]
    public async Task updates_dotted_field_names_with_field_paths_in_document_updates()
    {
        await AssertFieldPathUpdatesAsync("document", (_, document, data) => document.UpdateDataAsync(data));
    }

    [Fact]
    public async Task updates_dotted_field_names_with_field_paths_in_batch_updates()
    {
        await AssertFieldPathUpdatesAsync("batch", async (firestore, document, data) => {
            var batch = firestore.CreateBatch();
            batch.UpdateData(document, data);
            await batch.CommitAsync();
        });
    }

    [Fact]
    public async Task updates_dotted_field_names_with_field_paths_in_transaction_updates()
    {
        await AssertFieldPathUpdatesAsync("transaction", (firestore, document, data) =>
            firestore.RunTransactionAsync(transaction => {
                transaction.UpdateData(document, data);
                return true;
            }));
    }

    [Fact]
    public async Task rejects_document_id_field_path_in_updates()
    {
        var sut = CrossFirebaseFirestore.Current;
        var document = GetTestingDocument(sut, "field-path-document-id");
        await document.SetDataAsync(new Dictionary<object, object?> { { "count", 1L } });
        var data = new Dictionary<object, object?> { { FieldPath.DocumentId(), "other" } };

        var documentException = await Record.ExceptionAsync(() => document.UpdateDataAsync(data));
        var batchException = Record.Exception(() => sut.CreateBatch().UpdateData(document, data));

        // Both native SDKs reject the reserved __name__ field locally, with the same message.
        const string nativeMessage = "Document fields cannot begin and end with \"__\"";
        Assert.Contains(nativeMessage, documentException?.Message);
        Assert.Contains(nativeMessage, batchException?.Message);
        var stored = (await document.GetDocumentSnapshotAsync<Dictionary<string, long>>()).Data!;
        Assert.Equal(1L, Assert.Single(stored).Value);
    }

    private async Task AssertFieldPathUpdatesAsync(
        string writer,
        Func<IFirebaseFirestore, IDocumentReference, Dictionary<object, object?>, Task> updateAsync)
    {
        var sut = CrossFirebaseFirestore.Current;
        var single = GetTestingDocument(sut, $"field-path-{writer}-single");
        await single.SetDataAsync(CreateDottedScores());

        await updateAsync(sut, single, new Dictionary<object, object?> {
            { FieldPath.Of(["scores", DottedField]), 5L }
        });

        AssertScores(
            await single.GetDocumentSnapshotAsync<Dictionary<string, Dictionary<string, object?>>>(),
            (DottedField, 5L), ("removed.field", 1L), ("total", 1L), ("untouched", 1L));

        var mixed = GetTestingDocument(sut, $"field-path-{writer}-mixed");
        await mixed.SetDataAsync(CreateDottedScores());

        // A string key comes first, so the update can't depend on the FieldPath keys leading the dictionary.
        await updateAsync(sut, mixed, new Dictionary<object, object?> {
            { "scores.total", FieldValue.IntegerIncrement(2) },
            { FieldPath.Of(["scores", DottedField]), FieldValue.IntegerIncrement(4) },
            { FieldPath.Of(["scores", "removed.field"]), FieldValue.Delete() },
            { FieldPath.Of(["scores", "null.field"]), null },
            { "scores.added", 7L }
        });

        AssertScores(
            await mixed.GetDocumentSnapshotAsync<Dictionary<string, Dictionary<string, object?>>>(),
            (DottedField, 5L), ("added", 7L), ("null.field", null), ("total", 3L), ("untouched", 1L));
    }

    [AndroidFact]
    public async Task wraps_java_argument_exception_for_invalid_field_path()
    {
        var document = GetTestingDocument(CrossFirebaseFirestore.Current, "field-path-invalid");

        var exception = await Assert.ThrowsAsync<CrossPlatformFirebaseFirestoreException>(
            () => document.UpdateDataAsync(("scores..total", 1L)));

        NativeExceptionAssertions.JavaIllegalArgument(exception);
    }

    [AndroidFact]
    public void wraps_java_argument_exception_for_invalid_field_path_in_synchronous_members()
    {
        var sut = CrossFirebaseFirestore.Current;
        var document = GetTestingDocument(sut, "field-path-invalid");

        NativeExceptionAssertions.JavaIllegalArgument(Assert.Throws<CrossPlatformFirebaseFirestoreException>(
            () => GetTestingCollection(sut).WhereEqualsTo("scores..total", 1L)));
        NativeExceptionAssertions.JavaIllegalArgument(Assert.Throws<CrossPlatformFirebaseFirestoreException>(
            () => sut.CreateBatch().UpdateData(document, ("scores..total", 1L))));
    }

    [AndroidFact]
    public async Task run_transaction_throws_wrapped_java_argument_exception_unchanged()
    {
        var sut = CrossFirebaseFirestore.Current;
        var document = GetTestingDocument(sut, "field-path-invalid");

        // Not a FirebaseFirestoreException, so the native SDK doesn't retry the transaction.
        Exception? writeException = null;
        var attempts = 0;
        var exception = await Record.ExceptionAsync(() => sut.RunTransactionAsync<object?>(transaction => {
            attempts++;
            try {
                transaction.UpdateData(document, ("scores..total", 1L));
            } catch(Exception e) {
                writeException = e;
                throw;
            }
            return null;
        }));

        Assert.Equal(1, attempts);
        Assert.Same(writeException, exception);
        NativeExceptionAssertions.JavaIllegalArgument(
            Assert.IsType<CrossPlatformFirebaseFirestoreException>(exception));
    }

    private static Dictionary<object, object?> CreateDottedScores()
    {
        return new Dictionary<object, object?> {
            {
                "scores",
                new Dictionary<object, object?> {
                    { DottedField, 1L },
                    { "removed.field", 1L },
                    { "total", 1L },
                    { "untouched", 1L }
                }
            }
        };
    }

    private static void AssertScores(
        IDocumentSnapshot<Dictionary<string, Dictionary<string, object?>>> snapshot,
        params (string Field, long? Value)[] expected)
    {
        // The only top-level field must be "scores": a stringified FieldPath key would add another one.
        var scores = Assert.Single(snapshot.Data!);
        Assert.Equal("scores", scores.Key);
        Assert.Equal(
            expected.OrderBy(x => x.Field, StringComparer.Ordinal),
            scores.Value
                .Select(x => (x.Key, x.Value is null ? (long?) null : Convert.ToInt64(x.Value)))
                .OrderBy(x => x.Key, StringComparer.Ordinal));
    }
}