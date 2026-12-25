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

        var exception = await AssertStorageFailureAsync(transferTask.AwaitAsync(), "cancelled missing storage download");
        StorageErrorAssertions.Canceled(exception);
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
    public async Task reports_the_error_of_the_resumed_download()
    {
        var reference = CrossFirebaseStorage
            .Current
            .GetRootReference()
            .GetChild($"texts/{IntegrationTestData.UniqueFileName("resumed", ".txt")}");
        // The folder doesn't exist, so the download still fails once the object does, but with another error.
        var missingFolder = Path.Combine(FileSystem.CacheDirectory, IntegrationTestData.UniqueId("missing_folder"));
        var transferTask = reference.DownloadFile(Path.Combine(missingFolder, "resumed.txt"));
        await AssertObjectNotFoundAsync(transferTask.AwaitAsync(), "missing storage download failure");
        await reference.PutBytes("resumed download"u8.ToArray()).AwaitAsync();

        transferTask.Resume();

        var exception = await AssertStorageFailureAsync(transferTask.AwaitAsync(), "resumed storage download");
        StorageErrorAssertions.LocalFileNotWritable(exception);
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


    [AndroidFact]
    public async Task awaits_resumed_download_until_it_finishes_after_an_awaited_failure()
    {
        var transferTask = DownloadMissingObject();
        // the native task keeps this failure, so it can't tell a resumed transfer from a failed one
        await AssertObjectNotFoundAsync(transferTask.AwaitAsync(), "missing storage download failure");
        var failures = 0;
        var secondAwait = new TaskCompletionSource<Task>(TaskCreationOptions.RunContinuationsAsynchronously);
        // The download has already failed, so the observer is notified right away. It awaits and resumes in one callback,
        // so the download is running again when the await is first notified. The second failure is the resumed download's.
        Action<IStorageTaskSnapshot> observer = _ => {
            if(Interlocked.Increment(ref failures) == 1) {
                var transfer = transferTask.AwaitAsync();
                transferTask.Resume();
                secondAwait.SetResult(transfer);
            }
        };
        transferTask.AddObserver(StorageTaskStatus.Failure, observer);

        try {
            var transfer = await secondAwait.Task.WaitForTestAsync(
                IntegrationTestTimeouts.Callback,
                "storage download failure notification");
            await AssertObjectNotFoundAsync(transfer, "resumed storage download");
            Assert.Equal(2, Volatile.Read(ref failures));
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
        StorageErrorAssertions.ObjectNotFound(await AssertStorageFailureAsync(transfer, operationName));
    }

    private static Task<CrossPlatformFirebaseStorageException> AssertStorageFailureAsync(
        Task transfer,
        string operationName)
    {
        return Assert.ThrowsAsync<CrossPlatformFirebaseStorageException>(
            () => transfer.WaitForTestAsync(IntegrationTestTimeouts.LongCallback, operationName));
    }
}