using Plugin.Firebase.Storage;

namespace Plugin.Firebase.IntegrationTests.Storage;

public sealed partial class StorageFixture
{
    [Fact]
    public async Task removes_observer_added_for_several_statuses()
    {
        await AssertRemovedObserverMissesPauseAsync(
            "texts/removed_observer_several_statuses.txt",
            StorageTaskStatus.Pause,
            StorageTaskStatus.Failure);
    }


    [Fact]
    public async Task removes_observer_added_twice_for_the_same_status()
    {
        await AssertRemovedObserverMissesPauseAsync(
            "texts/removed_observer_same_status.txt",
            StorageTaskStatus.Pause,
            StorageTaskStatus.Pause);
    }

    // Only the test itself pauses the upload, and it does so after it removed the observer. So no callback can be queued
    // before the removal, however long the test thread is held up.
    private static async Task AssertRemovedObserverMissesPauseAsync(string path, params StorageTaskStatus[] statuses)
    {
        // Large enough that the upload is still running when it gets paused.
        var transferTask = CrossFirebaseStorage
            .Current
            .GetReferenceFromPath(path)
            .PutBytes(new byte[8 * 1024 * 1024]);
        var removedObserverCall = new CallbackProbe<IStorageTaskSnapshot>();
        Action<IStorageTaskSnapshot> removedObserver = snapshot => removedObserverCall.TrySetResult(snapshot);
        foreach(var status in statuses) {
            transferTask.AddObserver(status, removedObserver);
        }
        transferTask.RemoveObserver(removedObserver);

        var control = new CallbackProbe<IStorageTaskSnapshot>();
        Action<IStorageTaskSnapshot> controlObserver = snapshot => control.TrySetResult(snapshot);
        // Android fails an upload that is paused before it starts running, so wait until it has sent something.
        Action<IStorageTaskSnapshot> progressObserver = snapshot => {
            if(snapshot.TransferredUnitCount > 0) {
                transferTask.Pause();
            }
        };
        transferTask.AddObserver(StorageTaskStatus.Pause, controlObserver);
        transferTask.AddObserver(StorageTaskStatus.Progress, progressObserver);

        try {
            await control.WaitAsync(
                IntegrationTestTimeouts.LongCallback,
                "storage upload pause snapshot of the control observer");
            // iOS notifies observers in any order. All callbacks are queued on the main thread, so let the others run too.
            await MainThread.InvokeOnMainThreadAsync(() => { });

            Assert.False(removedObserverCall.IsCompleted);
        }
        finally {
            transferTask.RemoveObserver(progressObserver);
            transferTask.RemoveObserver(controlObserver);
            transferTask.Cancel();
        }
    }
}