namespace Plugin.Firebase.Storage;

/// <summary>
/// A controllable Task that has a synchronized state machine.
/// </summary>
public interface IStorageTransferTask
{
    /// <summary>
    /// Waits for the transfer task to complete.
    /// </summary>
    /// <returns>A task that completes when the transfer is finished.</returns>
    /// <exception cref="Plugin.Firebase.Core.Exceptions.CrossPlatformFirebaseStorageException">
    /// The native SDK failed the transfer, for example because the object to download doesn't exist (error code
    /// <c>-13010</c>).
    /// </exception>
    Task AwaitAsync();

    /// <summary>
    /// Observes changes in the upload status: Progress, Pause, Success, and Failure.
    /// </summary>
    /// <param name="status">
    /// The <c>StorageTaskStatus</c> change to observe. <see cref="StorageTaskStatus.Unknown"/> can't be observed: Android
    /// throws an <see cref="ArgumentException"/>, and on iOS the native SDK terminates the process.
    /// </param>
    /// <param name="observer">
    /// A callback that fires every time the status event occurs, returns a <c>IStorageTaskSnapshot</c> containing the state of the task.
    /// </param>
    /// <returns>
    /// An <see cref="IDisposable"/> that removes this one registration when it is disposed. Every call adds its own
    /// registration, also for an observer that was added before.
    /// </returns>
    IDisposable AddObserver(StorageTaskStatus status, Action<IStorageTaskSnapshot> observer);

    /// <summary>
    /// Attempts to pause the task.
    /// </summary>
    void Pause();

    /// <summary>
    /// Attempts to resume a paused task.
    /// </summary>
    void Resume();

    /// <summary>
    /// Attempts to cancel the task.
    /// </summary>
    void Cancel();
}