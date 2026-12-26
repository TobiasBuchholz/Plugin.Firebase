namespace Plugin.Firebase.Storage.Internal;

/// <summary>
/// Tracks the native registrations of each transfer observer. The same observer can be added for several statuses, or
/// more than once for the same status, and every call creates its own native registration.
/// </summary>
internal sealed class TransferObserverRegistrations
{
    private readonly Dictionary<Action<IStorageTaskSnapshot>, List<Action>> _detachActions = new();

    /// <summary>
    /// Records one native registration of <paramref name="observer"/>.
    /// </summary>
    /// <param name="observer">The observer that was added.</param>
    /// <param name="detach">Removes this registration from the native task.</param>
    public void Add(Action<IStorageTaskSnapshot> observer, Action detach)
    {
        if(!_detachActions.TryGetValue(observer, out var detachActions)) {
            detachActions = new List<Action>();
            _detachActions[observer] = detachActions;
        }
        detachActions.Add(detach);
    }

    /// <summary>
    /// Detaches every registration of <paramref name="observer"/>. Does nothing if there are none.
    /// </summary>
    /// <param name="observer">The observer to remove.</param>
    public void Remove(Action<IStorageTaskSnapshot> observer)
    {
        if(_detachActions.Remove(observer, out var detachActions)) {
            foreach(var detach in detachActions) {
                detach();
            }
        }
    }
}