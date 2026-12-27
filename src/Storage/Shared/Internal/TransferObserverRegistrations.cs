namespace Plugin.Firebase.Storage.Internal;

/// <summary>
/// Tracks the native registrations of each transfer observer. The same observer can be added for several statuses, or
/// more than once for the same status, and every call creates its own native registration.
/// </summary>
/// <remarks>
/// Adding and removing are serialized, like on the native tasks, so a removal on one thread can't miss a registration
/// that another thread is making.
/// </remarks>
internal sealed class TransferObserverRegistrations
{
    private readonly Lock _gate = new();
    private readonly Dictionary<Action<IStorageTaskSnapshot>, List<Action>> _detachActions = new();

    /// <summary>
    /// Creates one native registration of <paramref name="observer"/> and records it.
    /// </summary>
    /// <param name="observer">The observer to add.</param>
    /// <param name="register">
    /// Adds the observer to the native task and returns the action that removes this registration again.
    /// </param>
    public void Add(Action<IStorageTaskSnapshot> observer, Func<Action> register)
    {
        // The native SDKs never see a null observer, because the platform wrappers pass their own callback.
        ArgumentNullException.ThrowIfNull(observer);

        lock(_gate) {
            var detach = register();
            if(!_detachActions.TryGetValue(observer, out var detachActions)) {
                detachActions = new List<Action>();
                _detachActions[observer] = detachActions;
            }
            detachActions.Add(detach);
        }
    }

    /// <summary>
    /// Detaches every registration of <paramref name="observer"/>. Does nothing if there are none.
    /// </summary>
    /// <param name="observer">The observer to remove.</param>
    public void Remove(Action<IStorageTaskSnapshot> observer)
    {
        lock(_gate) {
            if(_detachActions.Remove(observer, out var detachActions)) {
                foreach(var detach in detachActions) {
                    detach();
                }
            }
        }
    }
}