namespace Plugin.Firebase.Auth.Platforms.Android.PhoneNumber;

/// <summary>
/// Reports once when an activity stops, which is when the native SDK can drop the phone auth callbacks of a session
/// the activity was used for, including those another activity attached to it. Doesn't keep the activity alive once
/// it is unregistered.
/// </summary>
internal sealed class ActivityStopListener : Java.Lang.Object, Application.IActivityLifecycleCallbacks
{
    private Activity? _activity;
    private Action<Activity>? _onStopped;

    public ActivityStopListener(Activity activity, Action<Activity> onStopped)
    {
        _activity = activity;
        _onStopped = onStopped;
    }

    public void Register()
    {
        // Activity.RegisterActivityLifecycleCallbacks needs API 29
        _activity?.Application?.RegisterActivityLifecycleCallbacks(this);
    }

    public void Unregister()
    {
        // the activity's stop and the end of the native session can both get here, on different threads
        var activity = Interlocked.Exchange(ref _activity, null);
        _onStopped = null;
        activity?.Application?.UnregisterActivityLifecycleCallbacks(this);
    }

    public void OnActivityStopped(Activity activity)
    {
        var watched = _activity;
        var onStopped = _onStopped;
        if(watched is not null && activity.Equals(watched)) {
            Unregister();
            onStopped?.Invoke(watched);
        }
    }

    public void OnActivityCreated(Activity activity, Bundle? savedInstanceState)
    {
    }

    public void OnActivityStarted(Activity activity)
    {
    }

    public void OnActivityResumed(Activity activity)
    {
    }

    public void OnActivityPaused(Activity activity)
    {
    }

    public void OnActivitySaveInstanceState(Activity activity, Bundle outState)
    {
    }

    public void OnActivityDestroyed(Activity activity)
    {
    }
}