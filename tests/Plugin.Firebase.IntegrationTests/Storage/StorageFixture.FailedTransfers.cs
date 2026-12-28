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
        var transferTask = await FailDownloadThatFailsDifferentlyOnceResumedAsync();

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
        var registration = transferTask.AddObserver(StorageTaskStatus.Failure, observer);

        try {
            await AssertObjectNotFoundAsync(transferTask.AwaitAsync(), "storage download resumed by observer");
            Assert.True(hasResumed);
            await AssertObjectNotFoundAsync(transferTask.AwaitAsync(), "second await after observer resume");
        }
        finally {
            registration.Dispose();
        }
    }


    [AndroidFact]
    public async Task awaits_resumed_download_until_it_finishes_after_an_awaited_failure()
    {
        // The native task keeps this failure, so it can't tell a resumed transfer from a failed one.
        var transferTask = await FailDownloadThatFailsDifferentlyOnceResumedAsync();
        var hasResumed = false;
        var secondAwait = new TaskCompletionSource<Task>(TaskCreationOptions.RunContinuationsAsynchronously);
        // The download has already failed, so the observer is notified right away. It awaits and resumes in one callback,
        // so the await is first notified after the resume and must not report the failure from before it.
        Action<IStorageTaskSnapshot> observer = _ => {
            if(!hasResumed) {
                hasResumed = true;
                var transfer = transferTask.AwaitAsync();
                transferTask.Resume();
                secondAwait.SetResult(transfer);
            }
        };
        var registration = transferTask.AddObserver(StorageTaskStatus.Failure, observer);

        try {
            var transfer = await secondAwait.Task.WaitForTestAsync(
                IntegrationTestTimeouts.Callback,
                "storage download failure notification");
            var exception = await AssertStorageFailureAsync(transfer, "resumed storage download");
            StorageErrorAssertions.LocalFileNotWritable(exception);
        }
        finally {
            registration.Dispose();
        }
    }

    // Returns a download that failed because its object was missing. The object exists afterwards, but the local folder
    // doesn't, so the resumed download fails with another error.
    private static async Task<IStorageTransferTask> FailDownloadThatFailsDifferentlyOnceResumedAsync()
    {
        var reference = CrossFirebaseStorage
            .Current
            .GetRootReference()
            .GetChild($"texts/{IntegrationTestData.UniqueFileName("resumed", ".txt")}");
        var missingFolder = Path.Combine(FileSystem.CacheDirectory, IntegrationTestData.UniqueId("missing_folder"));
        var transferTask = reference.DownloadFile(Path.Combine(missingFolder, "resumed.txt"));
        await AssertObjectNotFoundAsync(transferTask.AwaitAsync(), "missing storage download failure");
        await reference.PutBytes("resumed download"u8.ToArray()).AwaitAsync();
        return transferTask;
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