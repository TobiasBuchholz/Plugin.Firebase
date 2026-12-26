using Plugin.Firebase.Storage;

namespace Plugin.Firebase.IntegrationTests.Storage;

public sealed partial class StorageFixture
{
    [Fact]
    public async Task removes_observer_added_for_several_statuses()
    {
        await AssertRemovedObserverGetsNoCallbackAsync(
            "texts/removed_observer_several_statuses.txt",
            StorageTaskStatus.Success,
            StorageTaskStatus.Progress);
    }


    [Fact]
    public async Task removes_observer_added_twice_for_the_same_status()
    {
        await AssertRemovedObserverGetsNoCallbackAsync(
            "texts/removed_observer_same_status.txt",
            StorageTaskStatus.Success,
            StorageTaskStatus.Success);
    }

    private static async Task AssertRemovedObserverGetsNoCallbackAsync(string path, params StorageTaskStatus[] statuses)
    {
        var transferTask = await StartPausedUploadAsync(path);
        var removedObserverCallback = new CallbackProbe<IStorageTaskSnapshot>();
        Action<IStorageTaskSnapshot> removedObserver = snapshot => removedObserverCallback.TrySetResult(snapshot);
        // A paused upload raises none of these statuses, so no callback can be queued before the observer is removed.
        foreach(var status in statuses) {
            transferTask.AddObserver(status, removedObserver);
        }
        transferTask.RemoveObserver(removedObserver);

        transferTask.Resume();
        await transferTask.AwaitAsync().WaitForTestAsync(
            IntegrationTestTimeouts.LongCallback,
            "resumed storage upload with removed observer");

        // Added after the upload finished, so its callback is queued behind those of observers that were still attached.
        var control = new CallbackProbe<IStorageTaskSnapshot>();
        Action<IStorageTaskSnapshot> controlObserver = snapshot => control.TrySetResult(snapshot);
        transferTask.AddObserver(StorageTaskStatus.Success, controlObserver);

        try {
            await control.WaitAsync(
                IntegrationTestTimeouts.Callback,
                "storage upload success snapshot of the control observer");

            Assert.False(removedObserverCallback.IsCompleted);
        }
        finally {
            transferTask.RemoveObserver(controlObserver);
        }
    }

    // Large enough that the upload is still running when it's paused right after it started.
    private static async Task<IStorageTransferTask> StartPausedUploadAsync(string path)
    {
        var transferTask = CrossFirebaseStorage
            .Current
            .GetReferenceFromPath(path)
            .PutBytes(new byte[1024 * 1024]);
        var paused = new CallbackProbe<IStorageTaskSnapshot>();
        Action<IStorageTaskSnapshot> pauseObserver = snapshot => paused.TrySetResult(snapshot);
        transferTask.AddObserver(StorageTaskStatus.Pause, pauseObserver);

        try {
            transferTask.Pause();
            await paused.WaitAsync(IntegrationTestTimeouts.Callback, "storage upload pause");
        }
        finally {
            transferTask.RemoveObserver(pauseObserver);
        }
        return transferTask;
    }
}
