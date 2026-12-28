using Plugin.Firebase.Storage;

namespace Plugin.Firebase.IntegrationTests.Storage;

public sealed partial class StorageFixture
{
    [Fact]
    public async Task disposing_a_registration_keeps_the_other_registration_of_the_observer()
    {
        await AssertPauseCallsAsync("texts/one_disposed_registration.txt", disposedRegistrations: 1, expectedCalls: 1);
    }


    [Fact]
    public async Task disposing_every_registration_removes_the_observer()
    {
        await AssertPauseCallsAsync("texts/all_disposed_registrations.txt", disposedRegistrations: 2, expectedCalls: 0);
    }


    [AndroidFact]
    public void rejects_observing_unknown_status()
    {
        var transferTask = DownloadMissingObject();

        Assert.Throws<ArgumentException>(() => transferTask.AddObserver(StorageTaskStatus.Unknown, _ => { }));
    }

    // Adds one observer twice for Pause and disposes some of the registrations before it pauses the upload. Only the test
    // itself pauses the upload, so no callback can be queued before that, however long the test thread is held up.
    private static async Task AssertPauseCallsAsync(string path, int disposedRegistrations, int expectedCalls)
    {
        // Large enough that the upload is still running when it gets paused.
        var transferTask = CrossFirebaseStorage
            .Current
            .GetReferenceFromPath(path)
            .PutBytes(new byte[8 * 1024 * 1024]);
        var calls = 0;
        Action<IStorageTaskSnapshot> observer = _ => Interlocked.Increment(ref calls);
        var registrations = new[] {
            transferTask.AddObserver(StorageTaskStatus.Pause, observer),
            transferTask.AddObserver(StorageTaskStatus.Pause, observer)
        };
        foreach(var registration in registrations.Take(disposedRegistrations)) {
            registration.Dispose();
        }

        var control = new CallbackProbe<IStorageTaskSnapshot>();
        using var controlRegistration = transferTask.AddObserver(
            StorageTaskStatus.Pause,
            snapshot => control.TrySetResult(snapshot));
        // Android fails an upload that is paused before it starts running, so wait until it has sent something.
        using var progressRegistration = transferTask.AddObserver(StorageTaskStatus.Progress, snapshot => {
            if(snapshot.TransferredUnitCount > 0) {
                transferTask.Pause();
            }
        });

        try {
            await control.WaitAsync(
                IntegrationTestTimeouts.LongCallback,
                "storage upload pause snapshot of the control observer");
            // iOS notifies observers in any order. All callbacks are queued on the main thread, so let the others run too.
            await MainThread.InvokeOnMainThreadAsync(() => { });

            Assert.Equal(expectedCalls, Volatile.Read(ref calls));
        }
        finally {
            foreach(var registration in registrations) {
                registration.Dispose();
            }
            transferTask.Cancel();
        }
    }
}