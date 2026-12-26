using Firebase.Storage;
using IOnCompleteListener = Android.Gms.Tasks.IOnCompleteListener;
using NativeTask = Android.Gms.Tasks.Task;
using Object = Java.Lang.Object;

namespace Plugin.Firebase.Storage.Platforms.Android.Listeners;

/// <summary>
/// Completes a .NET task with the first outcome of a <see cref="StorageTask"/>. A failed StorageTask can still be
/// cancelled or resumed, and it then notifies its completion listeners again.
/// </summary>
internal sealed class TransferCompletionListener : Object, IOnCompleteListener
{
    private readonly StorageTask _transferTask;
    private readonly TaskCompletionSource _completion = new();

    public TransferCompletionListener(StorageTask transferTask)
    {
        _transferTask = transferTask;
    }

    public Task Completion => _completion.Task;

    public void OnComplete(NativeTask task)
    {
        if(!task.IsComplete) {
            // The transfer was resumed before this callback ran. The listener is notified again when it finishes.
            return;
        }

        // Don't read task.Result or task.Exception: the native task keeps the first failure that was read from it, also
        // after the transfer was resumed or cancelled. The snapshot has the error of the current attempt.
        var isSuccessful = task.IsSuccessful;
        var exception = isSuccessful ? null : ((StorageTask.SnapshotBase) _transferTask.Snapshot).Error;
        if(!isSuccessful && (exception == null || !task.IsComplete)) {
            // The transfer was resumed on another thread since the check above. A resumed download keeps its old error
            // until the new request finishes, so a missing error alone doesn't show this.
            return;
        }

        // A second notification can already be queued, so removing the listener doesn't replace the TrySet calls.
        _transferTask.RemoveOnCompleteListener(this);
        if(exception == null) {
            _completion.TrySetResult();
        } else {
            _completion.TrySetException(exception);
        }
    }
}