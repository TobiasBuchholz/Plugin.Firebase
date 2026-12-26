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
    /// <param name="status">The <c>StorageTaskStatus</c> change to observe.</param>
    /// <param name="observer">
    /// A callback that fires every time the status event occurs, returns a <c>IStorageTaskSnapshot</c> containing the state of the task.
    /// </param>
    void AddObserver(StorageTaskStatus status, Action<IStorageTaskSnapshot> observer);

    /// <summary>
    /// Removes the observer action from every status it was added for.
    /// </summary>
    /// <param name="observer">The observer action of the task to remove.</param>
    void RemoveObserver(Action<IStorageTaskSnapshot> observer);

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