namespace Plugin.Firebase.Storage;

/// <summary>
/// A controllable Task that has a synchronized state machine.
/// </summary>
public interface IStorageTransferTask
{
    /// <summary>
    /// Waits for the transfer task to complete. Cancellation faults the task on both platforms.
    /// On iOS repeated calls report the first outcome, even after an attempt to resume a failed transfer.
    /// </summary>
    /// <returns>A task that completes when the transfer is finished.</returns>
    /// <exception cref="Plugin.Firebase.Core.Exceptions.CrossPlatformFirebaseStorageException">
    /// The native SDK failed the transfer, for example because the object to download doesn't exist (error code
    /// <c>-13010</c>).
    /// </exception>
    Task AwaitAsync();

    /// <summary>
    /// Observes changes in the upload status: Progress, Pause, Success, and Failure.
    /// Cancelling an active transfer triggers Failure on iOS.
    /// Android has a separate cancellation callback that this method does not expose.
    /// Use <see cref="AwaitAsync"/> to observe cancellation on either platform.
    /// </summary>
    /// <param name="status">The <c>StorageTaskStatus</c> change to observe.</param>
    /// <param name="observer">
    /// A callback that fires every time the status event occurs, returns a <c>IStorageTaskSnapshot</c> containing the state of the task.
    /// </param>
    void AddObserver(StorageTaskStatus status, Action<IStorageTaskSnapshot> observer);

    /// <summary>
    /// Removes the single observer action.
    /// </summary>
    /// <param name="observer">The observer action of the task to remove.</param>
    void RemoveObserver(Action<IStorageTaskSnapshot> observer);

    /// <summary>
    /// Attempts to pause the task.
    /// </summary>
    void Pause();

    /// <summary>
    /// Attempts to resume a paused task. Only Android reschedules failed transfers, and a failed
    /// download can immediately fail again. Start a new transfer to retry on both platforms.
    /// </summary>
    void Resume();

    /// <summary>
    /// Attempts to cancel the task. Only iOS notifies Failure observers on cancellation.
    /// Use <see cref="AwaitAsync"/> on both platforms. After failure, Android can still cancel
    /// the transfer, while iOS ignores this call.
    /// </summary>
    void Cancel();
}