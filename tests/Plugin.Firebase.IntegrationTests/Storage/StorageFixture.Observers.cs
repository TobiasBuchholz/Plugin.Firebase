using Plugin.Firebase.Storage;

namespace Plugin.Firebase.IntegrationTests.Storage;

public sealed partial class StorageFixture
{
    [Fact]
    public async Task removes_observer_added_for_several_statuses()
    {
        await AssertRemovedObserverMissesSuccessAsync(
            "texts/removed_observer_several_statuses.txt",
            StorageTaskStatus.Success,
            StorageTaskStatus.Progress);
    }


    [Fact]
    public async Task removes_observer_added_twice_for_the_same_status()
    {
        await AssertRemovedObserverMissesSuccessAsync(
            "texts/removed_observer_same_status.txt",
            StorageTaskStatus.Success,
            StorageTaskStatus.Success);
    }

    private static async Task AssertRemovedObserverMissesSuccessAsync(string path, params StorageTaskStatus[] statuses)
    {
        var transferTask = CrossFirebaseStorage
            .Current
            .GetReferenceFromPath(path)
            .PutBytes("Remove upload observer"u8.ToArray());
        var removedObserverSuccess = new CallbackProbe<IStorageTaskSnapshot>();
        // A progress callback can already be queued when the observer is removed, so only success snapshots count.
        Action<IStorageTaskSnapshot> removedObserver = snapshot => {
            if(IsUploadSuccess(snapshot)) {
                removedObserverSuccess.TrySetResult(snapshot);
            }
        };
        foreach(var status in statuses) {
            transferTask.AddObserver(status, removedObserver);
        }
        transferTask.RemoveObserver(removedObserver);

        await transferTask.AwaitAsync().WaitForTestAsync(
            IntegrationTestTimeouts.LongCallback,
            "storage upload with removed observer");

        // Added after the upload finished, so its callback is queued behind those of observers that were still attached.
        var control = new CallbackProbe<IStorageTaskSnapshot>();
        Action<IStorageTaskSnapshot> controlObserver = snapshot => control.TrySetResult(snapshot);
        transferTask.AddObserver(StorageTaskStatus.Success, controlObserver);

        try {
            var snapshot = await control.WaitAsync(
                IntegrationTestTimeouts.Callback,
                "storage upload success snapshot of the control observer");

            Assert.True(IsUploadSuccess(snapshot));
            Assert.False(removedObserverSuccess.IsCompleted);
        }
        finally {
            transferTask.RemoveObserver(controlObserver);
        }
    }

    // Only the success snapshot has the metadata that the server created for the uploaded object.
    private static bool IsUploadSuccess(IStorageTaskSnapshot snapshot)
    {
        return snapshot.Metadata?.CreationTime != null;
    }
}