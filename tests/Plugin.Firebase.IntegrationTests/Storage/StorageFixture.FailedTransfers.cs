using Plugin.Firebase.Core.Exceptions;
using Plugin.Firebase.Storage;

namespace Plugin.Firebase.IntegrationTests.Storage;

public sealed partial class StorageFixture
{
    // Android lets a failed transfer be cancelled or resumed, and then notifies completion listeners again on the main
    // thread. An exception in that callback ends the test app. Awaiting the transfer once more queues a later callback
    // on the same thread, so the repeated notification has been handled when the second await returns.

    [AndroidFact]
    public async Task cancels_failed_download_after_awaiting_it()
    {
        var transferTask = DownloadMissingObject();
        var firstAwait = transferTask.AwaitAsync();
        await AssertObjectNotFoundAsync(firstAwait, "missing storage download failure");

        transferTask.Cancel();

        await AssertObjectNotFoundAsync(transferTask.AwaitAsync(), "cancelled missing storage download");
        await AssertObjectNotFoundAsync(firstAwait, "first await after cancel");
    }


    [AndroidFact]
    public async Task resumes_failed_download_after_awaiting_it()
    {
        var transferTask = DownloadMissingObject();
        var firstAwait = transferTask.AwaitAsync();
        await AssertObjectNotFoundAsync(firstAwait, "missing storage download failure");

        transferTask.Resume();

        await AssertObjectNotFoundAsync(transferTask.AwaitAsync(), "resumed missing storage download");
        await AssertObjectNotFoundAsync(firstAwait, "first await after resume");
    }


    [AndroidFact]
    public async Task resumes_failed_download_from_failure_observer()
    {
        var transferTask = DownloadMissingObject();
        var hasResumed = false;
        Action<IStorageTaskSnapshot> observer = _ => {
            if(!hasResumed) {
                hasResumed = true;
                transferTask.Resume();
            }
        };
        transferTask.AddObserver(StorageTaskStatus.Failure, observer);

        try {
            await AssertObjectNotFoundAsync(transferTask.AwaitAsync(), "storage download resumed by observer");
            Assert.True(hasResumed);
            await AssertObjectNotFoundAsync(transferTask.AwaitAsync(), "second await after observer resume");
        }
        finally {
            transferTask.RemoveObserver(observer);
        }
    }

    private static IStorageTransferTask DownloadMissingObject()
    {
        return MissingObjectReference().DownloadFile(
            Path.Combine(FileSystem.CacheDirectory, IntegrationTestData.UniqueFileName("missing", ".txt")));
    }

    private static async Task AssertObjectNotFoundAsync(Task transfer, string operationName)
    {
        var exception = await Assert.ThrowsAsync<CrossPlatformFirebaseStorageException>(
            () => transfer.WaitForTestAsync(IntegrationTestTimeouts.LongCallback, operationName));
        StorageErrorAssertions.ObjectNotFound(exception);
    }
}