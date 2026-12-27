using Plugin.Firebase.Firestore;

namespace Plugin.Firebase.IntegrationTests.Firestore;

public sealed partial class FirestoreFixture
{
    // tests/cloud-functions/firestore.rules rejects reads from any collection with this name.
    private const string ListenerDeniedCollection = "listener_denied";

    [EmulatorBackendFact]
    public async Task surfaces_cross_platform_exception_when_document_listener_is_rejected()
    {
        var sut = CrossFirebaseFirestore.Current;
        var document = sut.GetDocument(
            $"{ListenerDeniedCollection}/{IntegrationTestData.UniqueId("document")}");

        var changeCount = 0;
        var error = new CallbackProbe<Exception>();
        // Leaving the scope removes the listener after it failed, which must not throw.
        using var registration = document.AddSnapshotListener<SimpleItem>(
            _ => Interlocked.Increment(ref changeCount),
            e => error.TrySetResult(e));

        var exception = await error.WaitAsync(
            IntegrationTestTimeouts.Callback,
            "rejected Firestore document listener error");

        FirestoreErrorAssertions.PermissionDeniedFailure(exception);
        Assert.Equal(0, Volatile.Read(ref changeCount));
    }

    [EmulatorBackendFact]
    public async Task surfaces_cross_platform_exception_when_query_listener_is_rejected()
    {
        var sut = CrossFirebaseFirestore.Current;
        var query = sut
            .GetCollection(ListenerDeniedCollection)
            .WhereEqualsTo("title", IntegrationTestData.UniqueId("title"));

        var changeCount = 0;
        var error = new CallbackProbe<Exception>();
        // Leaving the scope removes the listener after it failed, which must not throw.
        using var registration = query.AddSnapshotListener<SimpleItem>(
            _ => Interlocked.Increment(ref changeCount),
            e => error.TrySetResult(e));

        var exception = await error.WaitAsync(
            IntegrationTestTimeouts.Callback,
            "rejected Firestore query listener error");

        FirestoreErrorAssertions.PermissionDeniedFailure(exception);
        Assert.Equal(0, Volatile.Read(ref changeCount));
    }
}
