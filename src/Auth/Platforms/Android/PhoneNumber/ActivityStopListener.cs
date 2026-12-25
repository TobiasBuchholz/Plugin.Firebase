namespace Plugin.Firebase.Auth.Platforms.Android.PhoneNumber;

/// <summary>
/// Reports once when an activity stops, which is when the native SDK drops the phone auth callbacks bound to it.
/// </summary>
internal sealed class ActivityStopListener : Java.Lang.Object, Application.IActivityLifecycleCallbacks
{
    private readonly Activity _activity;
    private readonly Action _onStopped;

    public ActivityStopListener(Activity activity, Action onStopped)
    {
        _activity = activity;
        _onStopped = onStopped;
    }

    public void Register()
    {
        // Activity.RegisterActivityLifecycleCallbacks needs API 29
        _activity.Application?.RegisterActivityLifecycleCallbacks(this);
    }

    public void Unregister()
    {
        _activity.Application?.UnregisterActivityLifecycleCallbacks(this);
    }

    public void OnActivityStopped(Activity activity)
    {
        if(activity.Equals(_activity)) {
            Unregister();
            _onStopped();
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