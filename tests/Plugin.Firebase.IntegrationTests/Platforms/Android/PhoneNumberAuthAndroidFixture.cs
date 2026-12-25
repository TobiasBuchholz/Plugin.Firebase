using System.Runtime.CompilerServices;
using Android.App;
using Plugin.Firebase.Auth.Platforms.Android.PhoneNumber;

namespace Plugin.Firebase.IntegrationTests.Auth;

[Collection("Sequential")]
[TestLogging]
[IntegrationTestFixture(IntegrationTestPackage.Auth)]
[Preserve(AllMembers = true)]
public sealed class PhoneNumberAuthAndroidFixture
{
    [Fact]
    public async Task activity_stop_listener_reports_the_watched_activity_once()
    {
        // an activity can only be created on a thread with a looper
        await MainThread.InvokeOnMainThreadAsync(() => {
            using var watched = new Activity();
            using var other = new Activity();
            var stopped = new List<Activity>();
            using var sut = new ActivityStopListener(watched, stopped.Add);

            sut.OnActivityStopped(other);
            Assert.Empty(stopped);

            sut.OnActivityStopped(watched);
            sut.OnActivityStopped(watched);
            Assert.Same(watched, Assert.Single(stopped));
        });
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task activity_stop_listener_releases_the_activity(bool activityStops)
    {
        // a pending verification still references the listener after the activity stopped
        var (sut, activity) = await MainThread.InvokeOnMainThreadAsync(() => CreateReleasedListener(activityStops));

        await IntegrationTestTasks.EventuallyAsync(
            () => {
                GC.Collect();
                GC.WaitForPendingFinalizers();
                Assert.False(activity.IsAlive, "The listener still holds the activity.");
            },
            IntegrationTestTimeouts.Callback);
        GC.KeepAlive(sut);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static (ActivityStopListener Listener, WeakReference Activity) CreateReleasedListener(bool activityStops)
    {
        var activity = new Activity();
        var listener = new ActivityStopListener(activity, _ => { });
        if(activityStops) {
            listener.OnActivityStopped(activity);
        } else {
            listener.Unregister();
        }
        return (listener, new WeakReference(activity));
    }
}