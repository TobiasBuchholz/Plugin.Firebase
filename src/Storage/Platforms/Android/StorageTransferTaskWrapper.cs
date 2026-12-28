using Firebase.Storage;
using Plugin.Firebase.Core.Platforms.Android;
using Plugin.Firebase.Storage.Internal;
using Plugin.Firebase.Storage.Platforms.Android.Listeners;
using OnSuccessListener = Plugin.Firebase.Storage.Platforms.Android.Listeners.OnSuccessListener;

namespace Plugin.Firebase.Storage.Platforms.Android;

public sealed class StorageTransferTaskWrapper : IStorageTransferTask
{
    private readonly StorageTask _transferTask;
    private readonly TransferObserverRegistrations _observerRegistrations;

    public StorageTransferTaskWrapper(StorageTask transferTask)
    {
        _transferTask = transferTask;
        _observerRegistrations = new TransferObserverRegistrations();
    }

    public Task AwaitAsync()
    {
        return StorageExceptionFactory.Wrap(() => {
            var listener = new TransferCompletionListener(_transferTask);
            _transferTask.AddOnCompleteListener(listener);
            return listener.Completion;
        });
    }

    public void AddObserver(StorageTaskStatus status, Action<IStorageTaskSnapshot> observer)
    {
        switch(status) {
            case StorageTaskStatus.Pause:
                ObserveStatusPause(observer);
                break;
            case StorageTaskStatus.Progress:
                ObserveStatusProgress(observer);
                break;
            case StorageTaskStatus.Success:
                ObserveStatusSuccess(observer);
                break;
            case StorageTaskStatus.Failure:
                ObserveStatusFailure(observer);
                break;
        }
    }

    private void ObserveStatusPause(Action<IStorageTaskSnapshot> observer)
    {
        var listener = new OnPausedListener(x => observer.Invoke(x.ToAbstract()));
        _observerRegistrations.Add(observer, () => {
            _transferTask.AddOnPausedListener(listener);
            return () => _transferTask.RemoveOnPausedListener(listener);
        });
    }

    private void ObserveStatusProgress(Action<IStorageTaskSnapshot> observer)
    {
        var listener = new OnProgressListener(x => observer.Invoke(x.ToAbstract()));
        _observerRegistrations.Add(observer, () => {
            _transferTask.AddOnProgressListener(listener);
            return () => _transferTask.RemoveOnProgressListener(listener);
        });
    }

    private void ObserveStatusSuccess(Action<IStorageTaskSnapshot> observer)
    {
        var listener = new OnSuccessListener(x => observer.Invoke(x.ToAbstract()));
        _observerRegistrations.Add(observer, () => {
            _transferTask.AddOnSuccessListener(listener);
            return () => _transferTask.RemoveOnSuccessListener(listener);
        });
    }

    private void ObserveStatusFailure(Action<IStorageTaskSnapshot> observer)
    {
        var listener = new OnFailureListener(x => observer.Invoke(StorageTaskTaskSnapshotWrapper.FromError(x)));
        _observerRegistrations.Add(observer, () => {
            _transferTask.AddOnFailureListener(listener);
            return () => _transferTask.RemoveOnFailureListener(listener);
        });
    }

    public void RemoveObserver(Action<IStorageTaskSnapshot> observer)
    {
        _observerRegistrations.Remove(observer);
    }

    public void Pause()
    {
        _transferTask.Pause();
    }

    public void Resume()
    {
        _transferTask.Resume();
    }

    public void Cancel()
    {
        _transferTask.Cancel();
    }
}