using Firebase.Storage;
using Plugin.Firebase.Core;
using Plugin.Firebase.Core.Platforms.Android;
using Plugin.Firebase.Storage.Platforms.Android.Listeners;
using OnSuccessListener = Plugin.Firebase.Storage.Platforms.Android.Listeners.OnSuccessListener;

namespace Plugin.Firebase.Storage.Platforms.Android;

public sealed class StorageTransferTaskWrapper : IStorageTransferTask
{
    private readonly StorageTask _transferTask;

    public StorageTransferTaskWrapper(StorageTask transferTask)
    {
        _transferTask = transferTask;
    }

    public Task AwaitAsync()
    {
        return StorageExceptionFactory.Wrap(() => {
            var listener = new TransferCompletionListener(_transferTask);
            _transferTask.AddOnCompleteListener(listener);
            return listener.Completion;
        });
    }

    public IDisposable AddObserver(StorageTaskStatus status, Action<IStorageTaskSnapshot> observer)
    {
        ArgumentNullException.ThrowIfNull(observer);

        return status switch {
            StorageTaskStatus.Pause => ObserveStatusPause(observer),
            StorageTaskStatus.Progress => ObserveStatusProgress(observer),
            StorageTaskStatus.Success => ObserveStatusSuccess(observer),
            StorageTaskStatus.Failure => ObserveStatusFailure(observer),
            _ => throw new ArgumentException(
                $"There is no native listener for {nameof(StorageTaskStatus)} {status}",
                nameof(status))
        };
    }

    private IDisposable ObserveStatusPause(Action<IStorageTaskSnapshot> observer)
    {
        var listener = new OnPausedListener(x => observer.Invoke(x.ToAbstract()));
        _transferTask.AddOnPausedListener(listener);
        return new DisposableWithAction(() => _transferTask.RemoveOnPausedListener(listener));
    }

    private IDisposable ObserveStatusProgress(Action<IStorageTaskSnapshot> observer)
    {
        var listener = new OnProgressListener(x => observer.Invoke(x.ToAbstract()));
        _transferTask.AddOnProgressListener(listener);
        return new DisposableWithAction(() => _transferTask.RemoveOnProgressListener(listener));
    }

    private IDisposable ObserveStatusSuccess(Action<IStorageTaskSnapshot> observer)
    {
        var listener = new OnSuccessListener(x => observer.Invoke(x.ToAbstract()));
        _transferTask.AddOnSuccessListener(listener);
        return new DisposableWithAction(() => _transferTask.RemoveOnSuccessListener(listener));
    }

    private IDisposable ObserveStatusFailure(Action<IStorageTaskSnapshot> observer)
    {
        var listener = new OnFailureListener(x => observer.Invoke(StorageTaskTaskSnapshotWrapper.FromError(x)));
        _transferTask.AddOnFailureListener(listener);
        return new DisposableWithAction(() => _transferTask.RemoveOnFailureListener(listener));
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