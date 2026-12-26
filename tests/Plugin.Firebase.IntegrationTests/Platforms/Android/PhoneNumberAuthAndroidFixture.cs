using System.Runtime.CompilerServices;
using System.Text.Json;
using Android.App;
using Android.OS;
using Plugin.Firebase.Auth;
using Plugin.Firebase.Auth.Platforms.Android.PhoneNumber;

namespace Plugin.Firebase.IntegrationTests.Auth;

[Collection("Sequential")]
[TestLogging]
[IntegrationTestFixture(IntegrationTestPackage.Auth)]
[Preserve(AllMembers = true)]
public sealed class PhoneNumberAuthAndroidFixture
{
    private static readonly HttpClient HttpClient = new();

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

    [Fact]
    public async Task verification_from_background_thread_starts_on_main_thread()
    {
        var lookedUpOnMainThread = false;
        var sut = new PhoneNumberAuth();

        // the activity lookup fails, so the native SDK is never called
        var task = Task.Run(() => sut.VerifyPhoneNumberAsync(
            () => {
                lookedUpOnMainThread = Looper.MainLooper!.Equals(Looper.MyLooper());
                throw new InvalidOperationException("no activity");
            },
            "+15555550100"));

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => task.WaitForTestAsync(IntegrationTestTimeouts.Callback, "verification start posted to the main thread"));
        Assert.True(lookedUpOnMainThread);
    }

    [Fact]
    public async Task verification_start_on_main_thread_runs_before_returning()
    {
        await MainThread.InvokeOnMainThreadAsync(() => {
            var started = false;
            var expected = new TaskCompletionSource().Task;

            var task = PhoneNumberAuth.StartOnMainThread(() => {
                started = true;
                return expected;
            });

            Assert.True(started);
            Assert.Same(expected, task);
        });
    }

    [EmulatorBackendFact]
    public async Task repeat_call_sends_no_new_code_until_resend_token_is_passed()
    {
        var sut = CrossFirebaseAuth.Current;
        // a new number, so no native session from an earlier run is reused
        var phoneNumber = $"+1650555{Random.Shared.Next(1000, 10000)}";
        Assert.Null(sut.GetForceResendingToken(phoneNumber));

        await sut.VerifyPhoneNumberAsync(phoneNumber).WaitForTestAsync(
            IntegrationTestTimeouts.PhoneVerification,
            "first phone number verification");
        var repeat = sut.VerifyPhoneNumberAsync(phoneNumber);
        await Task.Delay(IntegrationTestTimeouts.ShortCallback);

        // the repeat call may already have completed: without Google Play services, native ends its wait for the SMS at once
        Assert.Single(await GetAuthEmulatorCodesAsync(phoneNumber));

        var token = sut.GetForceResendingToken(phoneNumber);
        Assert.NotNull(token);
        await sut.VerifyPhoneNumberAsync(phoneNumber, token).WaitForTestAsync(
            IntegrationTestTimeouts.PhoneVerification,
            "phone number verification with the resend token");
        await repeat.WaitForTestAsync(IntegrationTestTimeouts.Callback, "repeat call, at the latest completed by the resend");

        var codes = await GetAuthEmulatorCodesAsync(phoneNumber);
        Assert.Equal(2, codes.Count);
        var user = await sut.SignInWithPhoneNumberVerificationCodeAsync(codes[^1]);
        await using var testUser = AuthTestUserScope.TrackCurrentUser(sut);
        Assert.Equal(user.Uid, sut.CurrentUser!.Uid);
    }

    private static async Task<IReadOnlyList<string>> GetAuthEmulatorCodesAsync(string phoneNumber)
    {
        var endpoint = IntegrationTestEnvironment.AuthEmulatorEndpoint;
        var uri = $"http://{endpoint.Host}:{endpoint.Port}/emulator/v1/projects/{IntegrationTestEnvironment.ProjectId}/verificationCodes";
        using var document = JsonDocument.Parse(await HttpClient.GetStringAsync(uri));
        return document.RootElement
            .GetProperty("verificationCodes")
            .EnumerateArray()
            .Where(x => x.GetProperty("phoneNumber").GetString() == phoneNumber)
            .Select(x => x.GetProperty("code").GetString()!)
            .ToList();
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