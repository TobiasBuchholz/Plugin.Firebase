using Plugin.Firebase.Core.Exceptions;
using Plugin.Firebase.Firestore;

namespace Plugin.Firebase.IntegrationTests.Firestore;

// Maps only take field names as keys. FieldPath keys that updates do accept are in FirestoreFixture.FieldPathUpdates.cs.
public sealed partial class FirestoreFixture
{
    [Fact]
    public async Task rejects_field_path_keys_in_document_sets()
    {
        var document = await CreateCountDocumentAsync("field-path-key-set");
        var data = CreateFieldPathKeyData();

        await RejectsFieldPathKeyAsync(() => document.SetDataAsync(data));
        await RejectsFieldPathKeyAsync(() => document.SetDataAsync(data, SetOptions.Merge()));
        await RejectsFieldPathKeyAsync(() => document.SetDataAsync((FieldPath.Of(["scores", DottedField]), 1L)));
        await RejectsFieldPathKeyAsync(() => document.SetDataAsync((FieldPath.DocumentId(), "other")));

        await AssertCountUnchangedAsync(document);
    }

    [Fact]
    public async Task rejects_field_path_keys_in_batch_sets()
    {
        var document = await CreateCountDocumentAsync("field-path-key-batch");
        var batch = CrossFirebaseFirestore.Current.CreateBatch();
        var data = CreateFieldPathKeyData();

        await RejectsFieldPathKeyAsync(() => {
            batch.SetData(document, data);
            return batch.CommitAsync();
        });
        await RejectsFieldPathKeyAsync(() => {
            batch.SetData(document, data, SetOptions.Merge());
            return batch.CommitAsync();
        });

        await AssertCountUnchangedAsync(document);
    }

    [Fact]
    public async Task rejects_field_path_keys_in_transaction_sets()
    {
        var document = await CreateCountDocumentAsync("field-path-key-transaction");
        var data = CreateFieldPathKeyData();

        foreach(var options in new[] { null, SetOptions.Merge() }) {
            // The key is rejected inside the update function, so the ArgumentException is the inner exception.
            var failure = await Assert.ThrowsAnyAsync<FirebaseException>(() =>
                CrossFirebaseFirestore.Current.RunTransactionAsync(transaction => {
                    transaction.SetData(document, data, options);
                    return true;
                }));
            AssertFieldPathKeyMessage(Assert.IsType<ArgumentException>(failure.InnerException));
        }

        await AssertCountUnchangedAsync(document);
    }

    [Fact]
    public async Task rejects_field_path_keys_in_added_documents()
    {
        var document = await CreateCountDocumentAsync("field-path-key-add");
        var collection = GetTestingCollection(CrossFirebaseFirestore.Current);

        await RejectsFieldPathKeyAsync(() => collection.AddDocumentAsync(CreateFieldPathKeyData()));

        var snapshot = await collection.GetDocumentsAsync<Dictionary<string, long>>(Source.Server);
        Assert.Equal(document.Id, Assert.Single(snapshot.Documents).Reference.Id);
        await AssertCountUnchangedAsync(document);
    }

    [Fact]
    public async Task rejects_field_path_keys_in_nested_maps()
    {
        var document = await CreateCountDocumentAsync("field-path-key-nested");
        var map = new Dictionary<object, object?> { { FieldPath.Of([DottedField]), 1L } };

        await RejectsFieldPathKeyAsync(() => document.SetDataAsync(new Dictionary<object, object?> { { "scores", map } }));
        await RejectsFieldPathKeyAsync(() => document.SetDataAsync(new Dictionary<object, object?> {
            { "scores", new List<object> { map } }
        }));
        await RejectsFieldPathKeyAsync(() => document.UpdateDataAsync(("scores", map)));
        await RejectsFieldPathKeyAsync(() => document.UpdateDataAsync(new Dictionary<object, object?> { { "scores", map } }));
        // The top-level FieldPath key is fine here, only the one in the map isn't.
        await RejectsFieldPathKeyAsync(() => document.UpdateDataAsync(new Dictionary<object, object?> {
            { FieldPath.Of(["scores"]), map }
        }));

        await AssertCountUnchangedAsync(document);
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

    private static Dictionary<object, object?> CreateFieldPathKeyData()
    {
        return new Dictionary<object, object?> {
            { FieldPath.Of(["scores", DottedField]), 1L },
            { FieldPath.Of(["scores", "c@d.com"]), 2L }
        };
    }

    private static async Task RejectsFieldPathKeyAsync(Func<Task> write)
    {
        // Covers both a synchronous throw and a faulted task.
        AssertFieldPathKeyMessage(await Assert.ThrowsAsync<ArgumentException>(write));
    }

    private static void AssertFieldPathKeyMessage(ArgumentException exception)
    {
        Assert.Contains("FieldPath keys only work as top-level keys of an update", exception.Message);
    }

    private static async Task AssertCountUnchangedAsync(IDocumentReference document)
    {
        var stored = (await document.GetDocumentSnapshotAsync<Dictionary<string, long>>(Source.Server)).Data!;
        var field = Assert.Single(stored);
        Assert.Equal("count", field.Key);
        Assert.Equal(1L, field.Value);
    }
}