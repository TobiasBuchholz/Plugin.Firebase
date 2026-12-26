using Plugin.Firebase.Core.Exceptions;
using Plugin.Firebase.Firestore;

namespace Plugin.Firebase.IntegrationTests.Firestore;

// Maps only take strings as keys. FieldPath keys that updates do accept are in FirestoreFixture.FieldPathUpdates.cs.
public sealed partial class FirestoreFixture
{
    [Fact]
    public async Task rejects_keys_that_are_not_strings_in_document_sets()
    {
        var document = await CreateCountDocumentAsync("map-key-set");

        foreach(var key in CreateNonStringKeys()) {
            var data = new Dictionary<object, object?> { { key, 1L } };
            await RejectsMapKeyAsync(() => document.SetDataAsync(data));
            await RejectsMapKeyAsync(() => document.SetDataAsync(data, SetOptions.Merge()));
            await RejectsMapKeyAsync(() => document.SetDataAsync((key, 1L)));
        }
        await RejectsMapKeyAsync(() => document.SetDataAsync((FieldPath.DocumentId(), "other")));
        // binds to the object overload
        await RejectsMapKeyAsync(() => document.SetDataAsync(new Dictionary<int, string> { { 1, "a" } }));

        await AssertCountUnchangedAsync(document);
    }

    [Fact]
    public async Task rejects_keys_that_are_not_strings_in_batch_sets()
    {
        var document = await CreateCountDocumentAsync("map-key-batch-set");

        foreach(var key in CreateNonStringKeys()) {
            var data = new Dictionary<object, object?> { { key, 1L } };
            await RejectsMapKeyInBatchAsync(batch => batch.SetData(document, data));
            await RejectsMapKeyInBatchAsync(batch => batch.SetData(document, data, SetOptions.Merge()));
        }

        await AssertCountUnchangedAsync(document);
    }

    [Fact]
    public async Task rejects_keys_that_are_not_strings_in_transaction_sets()
    {
        var document = await CreateCountDocumentAsync("map-key-transaction-set");

        foreach(var key in CreateNonStringKeys()) {
            var data = new Dictionary<object, object?> { { key, 1L } };
            await RejectsMapKeyInTransactionAsync(transaction => transaction.SetData(document, data));
            await RejectsMapKeyInTransactionAsync(transaction => transaction.SetData(document, data, SetOptions.Merge()));
        }

        await AssertCountUnchangedAsync(document);
    }

    [Fact]
    public async Task rejects_keys_that_are_not_strings_in_added_documents()
    {
        var document = await CreateCountDocumentAsync("map-key-add");
        var collection = GetTestingCollection(CrossFirebaseFirestore.Current);

        foreach(var key in CreateNonStringKeys()) {
            await RejectsMapKeyAsync(() => collection.AddDocumentAsync(new Dictionary<object, object?> { { key, 1L } }));
        }

        var snapshot = await collection.GetDocumentsAsync<Dictionary<string, long>>(Source.Server);
        Assert.Equal(document.Id, Assert.Single(snapshot.Documents).Reference.Id);
        await AssertCountUnchangedAsync(document);
    }

    [Fact]
    public async Task rejects_keys_that_are_not_strings_in_updates()
    {
        var document = await CreateCountDocumentAsync("map-key-update");

        foreach(var key in new object[] { 1, PokeType.Fire }) {
            var data = new Dictionary<object, object?> { { key, 1L } };
            // Android sends an update with a FieldPath key through a different native overload.
            var mixed = new Dictionary<object, object?> { { FieldPath.Of(["count"]), 2L }, { key, 1L } };

            foreach(var update in new[] { data, mixed }) {
                await RejectsMapKeyAsync(() => document.UpdateDataAsync(update));
                await RejectsMapKeyInBatchAsync(batch => batch.UpdateData(document, update));
                await RejectsMapKeyInTransactionAsync(transaction => transaction.UpdateData(document, update));
            }
        }

        await AssertCountUnchangedAsync(document);
    }

    [Fact]
    public async Task rejects_keys_that_are_not_strings_in_nested_maps()
    {
        var document = await CreateCountDocumentAsync("map-key-nested");
        var maps = CreateNonStringKeys()
            .Select(key => (object) new Dictionary<object, object?> { { key, 1L } })
            .Append(new Dictionary<int, string> { { 1, "a" } });

        foreach(var map in maps) {
            foreach(var value in new[] { map, new List<object> { map } }) {
                var data = new Dictionary<object, object?> { { "scores", value } };
                await RejectsMapKeyAsync(() => document.SetDataAsync(data));
                await RejectsMapKeyAsync(() => document.UpdateDataAsync(data));
                await RejectsMapKeyAsync(() => document.UpdateDataAsync(("scores", value)));
                // The top-level FieldPath key is fine here, only the key in the map isn't.
                await RejectsMapKeyAsync(() => document.UpdateDataAsync(new Dictionary<object, object?> {
                    { FieldPath.Of(["scores"]), value }
                }));
                await RejectsMapKeyInBatchAsync(batch => batch.UpdateData(document, data));
                await RejectsMapKeyInTransactionAsync(transaction => transaction.UpdateData(document, data));
            }
        }

        await AssertCountUnchangedAsync(document);
    }

    [Fact]
    public void rejects_keys_that_are_not_strings_in_query_values()
    {
        var collection = GetTestingCollection(CrossFirebaseFirestore.Current);

        AssertMapKeyMessage(Assert.Throws<ArgumentException>(() =>
            collection.WhereEqualsTo("scores", new Dictionary<int, long> { { 1, 1L } })));
    }

    [Fact]
    public async Task sets_dotted_string_keys_as_literal_field_names()
    {
        var document = GetTestingDocument(CrossFirebaseFirestore.Current, "dotted-string-key-set");

        await document.SetDataAsync(new Dictionary<object, object?> { { "scores.total", 1L } });

        var stored = (await document.GetDocumentSnapshotAsync<Dictionary<string, long>>(Source.Server)).Data!;
        var field = Assert.Single(stored);
        Assert.Equal("scores.total", field.Key);
        Assert.Equal(1L, field.Value);
    }

    private async Task<IDocumentReference> CreateCountDocumentAsync(string documentId)
    {
        var document = GetTestingDocument(CrossFirebaseFirestore.Current, documentId);
        await document.SetDataAsync(new Dictionary<object, object?> { { "count", 1L } });
        return document;
    }

    private static object[] CreateNonStringKeys()
    {
        return [FieldPath.Of(["scores", DottedField]), 1, PokeType.Fire];
    }

    private static async Task RejectsMapKeyAsync(Func<Task> write)
    {
        // Covers both a synchronous throw and a faulted task.
        AssertMapKeyMessage(await Assert.ThrowsAsync<ArgumentException>(write));
    }

    private static Task RejectsMapKeyInBatchAsync(Action<IWriteBatch> write)
    {
        return RejectsMapKeyAsync(() => {
            var batch = CrossFirebaseFirestore.Current.CreateBatch();
            write(batch);
            return batch.CommitAsync();
        });
    }

    private static async Task RejectsMapKeyInTransactionAsync(Action<ITransaction> write)
    {
        // The key is rejected inside the update function, so the ArgumentException is the inner exception.
        var failure = await Assert.ThrowsAnyAsync<FirebaseException>(() =>
            CrossFirebaseFirestore.Current.RunTransactionAsync(transaction => {
                write(transaction);
                return true;
            }));
        AssertMapKeyMessage(Assert.IsType<ArgumentException>(failure.InnerException));
    }

    private static void AssertMapKeyMessage(ArgumentException exception)
    {
        Assert.Contains("Firestore field names are strings", exception.Message);
    }

    private static async Task AssertCountUnchangedAsync(IDocumentReference document)
    {
        var stored = (await document.GetDocumentSnapshotAsync<Dictionary<string, long>>(Source.Server)).Data!;
        var field = Assert.Single(stored);
        Assert.Equal("count", field.Key);
        Assert.Equal(1L, field.Value);
    }
}