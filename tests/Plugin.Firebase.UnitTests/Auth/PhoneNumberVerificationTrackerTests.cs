using System.Diagnostics;
using Microsoft.Extensions.Time.Testing;
using Plugin.Firebase.Auth.Internal;
using Request = Plugin.Firebase.Auth.Internal.PhoneNumberVerificationTracker<string, string>.Request;
using Tracker = Plugin.Firebase.Auth.Internal.PhoneNumberVerificationTracker<string, string>;

namespace Plugin.Firebase.UnitTests.Auth;

public class PhoneNumberVerificationTrackerTests
{
    private const string PhoneNumberA = "+15555550100";
    private const string PhoneNumberB = "+15555550101";
    private static readonly TimeSpan VerificationTimeout = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan OverlapTimeout = TimeSpan.FromSeconds(10);

    private readonly FakeTimeProvider _time = new();
    private readonly object _host = new();
    // one entry per native call: whether it passes the resend token
    private readonly List<bool> _nativeCalls = new();
    private readonly Tracker _sut;

    public PhoneNumberVerificationTrackerTests()
    {
        _sut = new Tracker(_time, VerificationTimeout);
    }

    [Fact]
    public void code_sent_completes_task_and_credential_uses_verification_id_and_code()
    {
        var (task, request) = Verify(PhoneNumberA);
        Assert.False(task.IsCompleted);

        request.OnCodeSent("vid-a", "token-a");

        Assert.True(task.IsCompletedSuccessfully);
        Assert.Equal("vid-a:123456", GetCredential("123456"));
    }

    [Fact]
    public void verification_failure_faults_task_with_reported_exception()
    {
        var failure = new InvalidOperationException("invalid phone number");
        var (task, request) = Verify(PhoneNumberA);

        request.OnVerificationFailed(failure);

        Assert.Same(failure, AssertFaultedWith<InvalidOperationException>(task));
        Assert.Throws<InvalidOperationException>(() => GetCredential("123456"));
    }

    [Fact]
    public void verification_completed_without_code_gives_credential_until_next_request()
    {
        var (task, request) = Verify(PhoneNumberA);

        request.OnVerificationCompleted("instant");

        Assert.True(task.IsCompletedSuccessfully);
        Assert.Equal("instant", GetCredential("ignored"));
        Assert.Equal("instant", GetCredential("ignored"));

        Verify(PhoneNumberA);

        Assert.Throws<InvalidOperationException>(() => GetCredential("ignored"));
    }

    [Fact]
    public void auto_retrieval_after_code_sent_keeps_using_verification_id_and_code()
    {
        var (_, request) = Verify(PhoneNumberA);
        request.OnCodeSent("vid-a", "token-a");

        request.OnVerificationCompleted("auto-retrieved");

        Assert.Equal("vid-a:123456", GetCredential("123456"));
    }

    [Fact]
    public void duplicate_terminal_callbacks_are_ignored()
    {
        var (failedTask, failed) = Verify(PhoneNumberA);
        failed.OnVerificationFailed(new InvalidOperationException("first"));
        failed.OnVerificationCompleted("late");
        AssertFaultedWith<InvalidOperationException>(failedTask);
        Assert.Throws<InvalidOperationException>(() => GetCredential("123456"));

        var (_, completed) = Verify(PhoneNumberA);
        completed.OnVerificationCompleted("first");
        completed.OnVerificationCompleted("second");
        completed.OnCodeAutoRetrievalTimeOut("vid-late");
        Assert.Equal("first", GetCredential("ignored"));
    }

    [Fact]
    public void double_tap_for_same_number_while_pending_returns_same_task_without_new_native_request()
    {
        var (first, request) = Verify(PhoneNumberA);

        var second = _sut.Start(PhoneNumberA, _host, (_, _) => throw new InvalidOperationException("not expected"));

        Assert.Same(first, second);
        request.OnCodeSent("vid-a", "token-a");
        Assert.True(second.IsCompletedSuccessfully);
        Assert.Single(_nativeCalls);
    }

    [Fact]
    public void retry_after_host_stopped_starts_native_verification_that_completes_both_tasks()
    {
        var (first, request) = Verify(PhoneNumberA);
        request.OnHostStopped(_host);

        var (second, retry) = Verify(PhoneNumberA);

        Assert.Equal(2, _nativeCalls.Count);
        Assert.False(first.IsCompleted);
        retry.OnCodeSent("vid-a", "token-a");
        Assert.True(first.IsCompletedSuccessfully);
        Assert.True(second.IsCompletedSuccessfully);
        Assert.Equal("vid-a:123456", GetCredential("123456"));
    }

    [Fact]
    public void retry_with_different_host_starts_native_verification_that_completes_both_tasks()
    {
        var (first, _) = Verify(PhoneNumberA);

        var (second, retry) = Verify(PhoneNumberA, new object());

        Assert.Equal(2, _nativeCalls.Count);
        retry.OnCodeSent("vid-a", "token-a");
        Assert.True(first.IsCompletedSuccessfully);
        Assert.True(second.IsCompletedSuccessfully);
    }

    [Fact]
    public void callbacks_from_before_the_retry_still_complete_it()
    {
        // native ignores a repeat call during app verification and keeps reporting to the first call's callbacks
        var (_, request) = Verify(PhoneNumberA);
        request.OnHostStopped(_host);
        var (retryTask, _) = Verify(PhoneNumberA);

        request.OnCodeSent("vid-a", "token-a");

        Assert.True(retryTask.IsCompletedSuccessfully);
        Assert.Equal("vid-a:123456", GetCredential("123456"));
    }

    [Fact]
    public void double_tap_on_retry_host_before_earlier_host_stops_is_deduplicated()
    {
        var (first, _) = Verify(PhoneNumberA);
        var newHost = new object();
        Verify(PhoneNumberA, newHost);

        var third = _sut.Start(PhoneNumberA, newHost, (_, _) => throw new InvalidOperationException("not expected"));

        Assert.Same(first, third);
        Assert.Equal(2, _nativeCalls.Count);
    }

    [Fact]
    public void stop_of_earlier_host_lets_next_call_from_retry_host_reach_native()
    {
        // the retry attached to the first host's native session, and that host's stop drops all of its callbacks
        var (first, request) = Verify(PhoneNumberA);
        var newHost = new object();
        var (second, _) = Verify(PhoneNumberA, newHost);
        request.OnHostStopped(_host);

        var (third, retry) = Verify(PhoneNumberA, newHost);

        Assert.Equal(3, _nativeCalls.Count);
        Assert.Same(first, third);
        retry.OnCodeSent("vid-a", "token-a");
        Assert.True(first.IsCompletedSuccessfully);
        Assert.True(second.IsCompletedSuccessfully);
        Assert.True(third.IsCompletedSuccessfully);
        Assert.Equal("vid-a:123456", GetCredential("123456"));
    }

    [Fact]
    public void call_after_fresh_attachment_following_earlier_host_stop_is_deduplicated_again()
    {
        var (first, request) = Verify(PhoneNumberA);
        var newHost = new object();
        Verify(PhoneNumberA, newHost);
        _time.Advance(TimeSpan.FromSeconds(100));
        request.OnHostStopped(_host);
        Verify(PhoneNumberA, newHost);

        // the reuse window and the timeout count from the fresh attachment
        _time.Advance(Tracker.NativeSessionReuseWindow - TimeSpan.FromTicks(1));
        var fourth = _sut.Start(PhoneNumberA, newHost, (_, _) => throw new InvalidOperationException("not expected"));

        Assert.Same(first, fourth);
        Assert.Equal(3, _nativeCalls.Count);
        _time.Advance(VerificationTimeout - Tracker.NativeSessionReuseWindow);
        Assert.False(first.IsCompleted);
        _time.Advance(TimeSpan.FromTicks(1));
        AssertFaultedWith<TimeoutException>(first);
    }

    [Fact]
    public void stop_of_later_host_lets_next_call_from_earlier_host_reach_native()
    {
        var (_, request) = Verify(PhoneNumberA);
        var laterHost = new object();
        Verify(PhoneNumberA, laterHost);
        Verify(PhoneNumberA);
        request.OnHostStopped(laterHost);

        Verify(PhoneNumberA);

        Assert.Equal(4, _nativeCalls.Count);
    }

    [Fact]
    public void stop_of_earlier_host_does_not_keep_any_host()
    {
        var (_, request) = Verify(PhoneNumberA);
        Verify(PhoneNumberA, new object());

        request.OnHostStopped(_host);

        Assert.Null(request.Host);
    }

    [Fact]
    public void every_stop_of_the_same_host_allows_another_retry()
    {
        var (_, request) = Verify(PhoneNumberA);
        request.OnHostStopped(_host);
        Verify(PhoneNumberA);
        request.OnHostStopped(_host);

        Verify(PhoneNumberA);

        Assert.Equal(3, _nativeCalls.Count);
    }

    [Fact]
    public void retry_attached_to_finished_native_session_can_be_retried_once_reuse_window_has_passed()
    {
        var (first, request) = Verify(PhoneNumberA);
        request.OnHostStopped(_host);
        _time.Advance(TimeSpan.FromSeconds(100));
        // native attaches this call to a session that already reported while the host was stopped, so it stays silent
        var (second, _) = Verify(PhoneNumberA);

        _time.Advance(Tracker.NativeSessionReuseWindow - TimeSpan.FromTicks(1));
        _ = _sut.Start(PhoneNumberA, _host, (_, _) => throw new InvalidOperationException("not expected"));
        _time.Advance(TimeSpan.FromTicks(1));
        var (third, retry) = Verify(PhoneNumberA);

        Assert.Equal(3, _nativeCalls.Count);
        Assert.False(first.IsCompleted);
        retry.OnCodeSent("vid-a", "token-a");
        Assert.True(first.IsCompletedSuccessfully);
        Assert.True(second.IsCompletedSuccessfully);
        Assert.True(third.IsCompletedSuccessfully);
        Assert.Equal("vid-a:123456", GetCredential("123456"));
    }

    [Fact]
    public void every_native_call_restarts_reuse_window()
    {
        Verify(PhoneNumberA);
        _time.Advance(Tracker.NativeSessionReuseWindow);
        Verify(PhoneNumberA);

        _time.Advance(Tracker.NativeSessionReuseWindow - TimeSpan.FromTicks(1));
        _ = _sut.Start(PhoneNumberA, _host, (_, _) => throw new InvalidOperationException("not expected"));
        _time.Advance(TimeSpan.FromTicks(1));
        Verify(PhoneNumberA);

        Assert.Equal(3, _nativeCalls.Count);
    }

    [Fact]
    public void retry_of_pending_resend_after_host_stopped_passes_no_resend_token()
    {
        // with the token, native would start a second verification and send another code
        var (_, first) = Verify(PhoneNumberA);
        first.OnCodeSent("vid-a1", "token-a1");
        var (_, resend) = Resend(PhoneNumberA);
        resend.OnHostStopped(_host);

        Verify(PhoneNumberA);

        Assert.Equal(new[] { false, true, false }, _nativeCalls);
        Assert.Equal("vid-a1:123456", GetCredential("123456"));
    }

    [Fact]
    public void retry_of_pending_resend_with_different_host_passes_no_resend_token()
    {
        var (_, first) = Verify(PhoneNumberA);
        first.OnCodeSent("vid-a1", "token-a1");
        Resend(PhoneNumberA);

        Verify(PhoneNumberA, new object());

        Assert.Equal(new[] { false, true, false }, _nativeCalls);
    }

    [Fact]
    public void retry_of_pending_resend_after_reuse_window_passes_no_resend_token()
    {
        var (_, first) = Verify(PhoneNumberA);
        first.OnCodeSent("vid-a1", "token-a1");
        Resend(PhoneNumberA);
        _time.Advance(Tracker.NativeSessionReuseWindow);

        Verify(PhoneNumberA);

        Assert.Equal(new[] { false, true, false }, _nativeCalls);
    }

    [Fact]
    public void timeout_of_previous_verification_does_not_end_pending_resend()
    {
        // native can attach the retry to the previous verification, whose auto-retrieval then times out
        var (_, first) = Verify(PhoneNumberA);
        first.OnCodeSent("vid-a1", "token-a1");
        var (task, resend) = Resend(PhoneNumberA);
        resend.OnHostStopped(_host);
        var (_, retry) = Verify(PhoneNumberA);

        retry.OnCodeAutoRetrievalTimeOut("vid-a1");

        Assert.False(task.IsCompleted);
        var failure = new InvalidOperationException("quota exceeded");
        resend.OnVerificationFailed(failure);
        Assert.Same(failure, AssertFaultedWith<InvalidOperationException>(task));
        Assert.Equal("vid-a1:123456", GetCredential("123456"));
    }

    [Fact]
    public void timeout_of_previous_verification_does_not_end_pending_resend_after_other_number()
    {
        var (_, first) = Verify(PhoneNumberA);
        first.OnCodeSent("vid-a1", "token-a1");
        var (_, other) = Verify(PhoneNumberB);
        other.OnCodeSent("vid-b", "token-b");
        var (task, resend) = Resend(PhoneNumberA);
        resend.OnHostStopped(_host);
        var (_, retry) = Verify(PhoneNumberA);

        retry.OnCodeAutoRetrievalTimeOut("vid-a1");

        Assert.False(task.IsCompleted);
        var failure = new InvalidOperationException("quota exceeded");
        resend.OnVerificationFailed(failure);
        Assert.Same(failure, AssertFaultedWith<InvalidOperationException>(task));
        Assert.Equal("vid-a1:123456", GetCredential("123456"));
    }

    [Fact]
    public void timeout_of_verification_whose_code_came_after_other_number_does_not_end_pending_resend()
    {
        var (_, first) = Verify(PhoneNumberA);
        Verify(PhoneNumberB);
        // the superseded request's late code
        first.OnCodeSent("vid-a1", "token-a1");
        var (task, resend) = Resend(PhoneNumberA);
        resend.OnHostStopped(_host);
        var (_, retry) = Verify(PhoneNumberA);

        retry.OnCodeAutoRetrievalTimeOut("vid-a1");

        Assert.False(task.IsCompleted);
        retry.OnCodeSent("vid-a2", "token-a2");
        Assert.True(task.IsCompletedSuccessfully);
        Assert.Equal("vid-a2:654321", GetCredential("654321"));
    }

    [Fact]
    public void request_started_before_other_number_completes_call_that_returned_to_it()
    {
        // native ignores a call for A during app verification and only reports to the first call's callbacks
        var (firstTask, first) = Verify(PhoneNumberA);
        Verify(PhoneNumberB);
        first.OnHostStopped(_host);
        var (task, _) = Verify(PhoneNumberA);

        first.OnCodeSent("vid-a", "token-a");

        Assert.Same(firstTask, task);
        Assert.Equal(3, _nativeCalls.Count);
        Assert.True(task.IsCompletedSuccessfully);
        Assert.Equal("vid-a:123456", GetCredential("123456"));
    }

    [Fact]
    public void verification_id_from_timeout_callback_stays_usable_until_new_code_is_sent()
    {
        var (_, first) = Verify(PhoneNumberA);
        first.OnCodeAutoRetrievalTimeOut("vid-a1");
        Verify(PhoneNumberB);

        Verify(PhoneNumberA);

        Assert.Equal("vid-a1:123456", GetCredential("123456"));
    }

    [Fact]
    public void code_sent_after_previous_code_was_auto_retrieved_is_used()
    {
        // native can attach the retry to the previous verification, whose SMS is then auto-retrieved
        var (_, first) = Verify(PhoneNumberA);
        first.OnCodeSent("vid-a1", "token-a1");
        var (task, resend) = Resend(PhoneNumberA);
        resend.OnHostStopped(_host);
        var (_, retry) = Verify(PhoneNumberA);

        retry.OnVerificationCompleted("auto-retrieved-a1");

        Assert.True(task.IsCompletedSuccessfully);
        Assert.Equal("auto-retrieved-a1", GetCredential("ignored"));
        resend.OnCodeSent("vid-a2", "token-a2");
        Assert.Equal("vid-a2:654321", GetCredential("654321"));
    }

    [Fact]
    public void timeout_callback_of_resend_without_code_sent_supplies_new_verification_id()
    {
        var (_, first) = Verify(PhoneNumberA);
        first.OnCodeSent("vid-a1", "token-a1");
        var (task, resend) = Resend(PhoneNumberA);

        resend.OnCodeAutoRetrievalTimeOut("vid-a2");

        Assert.True(task.IsCompletedSuccessfully);
        Assert.Equal("vid-a2:654321", GetCredential("654321"));
    }

    [Fact]
    public void request_after_retried_resend_completed_is_new_request()
    {
        var (_, first) = Verify(PhoneNumberA);
        first.OnCodeSent("vid-a1", "token-a1");
        var (_, resend) = Resend(PhoneNumberA);
        resend.OnHostStopped(_host);
        var (_, retry) = Verify(PhoneNumberA);
        retry.OnCodeSent("vid-a2", "token-a2");

        var (task, _) = Verify(PhoneNumberA);

        Assert.Equal(new[] { false, true, false, false }, _nativeCalls);
        Assert.Equal("token-a2", _sut.GetResendToken(PhoneNumberA));
        Assert.True(task.IsCompletedSuccessfully);
    }

    [Fact]
    public void retry_after_host_stopped_restarts_timeout()
    {
        var (task, request) = Verify(PhoneNumberA);
        _time.Advance(VerificationTimeout / 2);
        request.OnHostStopped(_host);
        Verify(PhoneNumberA);

        _time.Advance(VerificationTimeout - TimeSpan.FromTicks(1));
        Assert.False(task.IsCompleted);
        _time.Advance(TimeSpan.FromTicks(1));

        AssertFaultedWith<TimeoutException>(task);
    }

    [Fact]
    public void timeout_callback_already_running_during_retry_does_not_end_it()
    {
        var timers = new ManualTimeProvider();
        var sut = new Tracker(timers, VerificationTimeout);
        var first = sut.Start(PhoneNumberA, _host, (_, _) => { });
        var second = sut.Start(PhoneNumberA, new object(), (_, _) => { });
        Assert.Equal(2, timers.Created.Count);

        timers.Created[0].Fire();

        Assert.False(first.IsCompleted);
        Assert.False(second.IsCompleted);
        Assert.False(timers.Created[1].IsDisposed);
        timers.Created[1].Fire();
        AssertFaultedWith<TimeoutException>(first);
        AssertFaultedWith<TimeoutException>(second);
    }

    [Fact]
    public void synchronous_native_failure_of_retry_keeps_pending_request_and_allows_another_retry()
    {
        var (task, request) = Verify(PhoneNumberA);
        request.OnHostStopped(_host);

        Assert.Throws<ArgumentException>(() => StartWithSynchronousFailure(PhoneNumberA));

        Assert.False(task.IsCompleted);
        Verify(PhoneNumberA);
        Assert.Equal(2, _nativeCalls.Count);
        request.OnCodeSent("vid-a", "token-a");
        Assert.True(task.IsCompletedSuccessfully);
    }

    [Fact]
    public void host_stop_alone_does_not_end_pending_request()
    {
        var (task, request) = Verify(PhoneNumberA);

        request.OnHostStopped(_host);

        Assert.False(task.IsCompleted);
        _time.Advance(VerificationTimeout);
        AssertFaultedWith<TimeoutException>(task);
    }

    [Fact]
    public void finished_request_does_not_keep_host()
    {
        var (_, request) = Verify(PhoneNumberA);
        Assert.Same(_host, request.Host);

        request.OnCodeSent("vid-a", "token-a");

        Assert.Null(request.Host);
    }

    [Fact]
    public void first_request_for_number_passes_no_resend_token()
    {
        Verify(PhoneNumberA);

        Assert.Equal(new[] { false }, _nativeCalls);
    }

    [Fact]
    public void resend_starts_new_verification_with_resend_token()
    {
        var (_, first) = Verify(PhoneNumberA);
        first.OnCodeSent("vid-a1", "token-a1");

        var (task, second) = Resend(PhoneNumberA);

        Assert.Equal(new[] { false, true }, _nativeCalls);
        Assert.False(task.IsCompleted);
        // until the new code is sent, the previous code stays usable
        Assert.Equal("vid-a1:123456", GetCredential("123456"));

        second.OnCodeSent("vid-a2", "token-a2");

        Assert.True(task.IsCompletedSuccessfully);
        Assert.Equal("vid-a2:654321", GetCredential("654321"));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ordinary_repeat_after_code_sent_completes_at_once_and_keeps_code(bool hostStopped)
    {
        var (_, first) = Verify(PhoneNumberA);
        first.OnCodeSent("vid-a1", "token-a1");
        if(hostStopped) {
            // native dropped the callbacks and may never report again
            first.OnHostStopped(_host);
        }

        var (task, _) = Verify(PhoneNumberA);

        Assert.Equal(new[] { false, false }, _nativeCalls);
        Assert.True(task.IsCompletedSuccessfully);
        Assert.Equal("vid-a1:123456", GetCredential("123456"));
    }

    [Theory]
    [InlineData("completed")]
    [InlineData("failed")]
    [InlineData("timed out")]
    public void ordinary_repeat_after_native_session_ended_waits_for_new_verification(string end)
    {
        var (_, first) = Verify(PhoneNumberA);
        first.OnCodeSent("vid-a1", "token-a1");
        EndNativeSession(first, end);
        var failure = new InvalidOperationException("quota exceeded");

        var (task, repeat) = Verify(PhoneNumberA);

        Assert.False(task.IsCompleted);
        Assert.Equal("vid-a1:123456", GetCredential("123456"));
        repeat.OnVerificationFailed(failure);
        Assert.Same(failure, AssertFaultedWith<InvalidOperationException>(task));
    }

    [Theory]
    [InlineData("completed")]
    [InlineData("failed")]
    [InlineData("timed out")]
    public void end_reported_to_attached_repeat_makes_next_call_wait(string end)
    {
        // the stop dropped the first request's callbacks, so native reports the end to the repeat call's
        var (_, first) = Verify(PhoneNumberA);
        first.OnCodeSent("vid-a1", "token-a1");
        first.OnHostStopped(_host);
        var (attached, repeat) = Verify(PhoneNumberA);

        EndNativeSession(repeat, end);

        Assert.True(attached.IsCompletedSuccessfully);
        Assert.Equal("vid-a1:123456", GetCredential("123456"));
        var (task, next) = Verify(PhoneNumberA);
        Assert.False(task.IsCompleted);
        next.OnCodeSent("vid-a2", "token-a2");
        Assert.True(task.IsCompletedSuccessfully);
        Assert.Equal("vid-a2:654321", GetCredential("654321"));
    }

    [Fact]
    public void failed_resend_ends_native_session_for_ordinary_repeat()
    {
        var (_, first) = Verify(PhoneNumberA);
        first.OnCodeSent("vid-a1", "token-a1");
        var (_, resend) = Resend(PhoneNumberA);
        resend.OnVerificationFailed(new InvalidOperationException("quota exceeded"));

        var (task, _) = Verify(PhoneNumberA);

        Assert.False(task.IsCompleted);
    }

    [Fact]
    public void ordinary_repeat_waits_once_reuse_window_after_code_sent_has_passed()
    {
        var (_, first) = Verify(PhoneNumberA);
        // a reCAPTCHA challenge: native registers its session after it
        _time.Advance(TimeSpan.FromMinutes(1));
        first.OnCodeSent("vid-a1", "token-a1");

        _time.Advance(Tracker.NativeSessionReuseWindow - TimeSpan.FromTicks(1));
        var (withinWindow, _) = Verify(PhoneNumberA);
        // that call was attached, which restarted the window
        _time.Advance(Tracker.NativeSessionReuseWindow - TimeSpan.FromTicks(1));
        var (withinRestartedWindow, _) = Verify(PhoneNumberA);
        _time.Advance(Tracker.NativeSessionReuseWindow);
        var (afterWindow, _) = Verify(PhoneNumberA);

        Assert.True(withinWindow.IsCompletedSuccessfully);
        Assert.True(withinRestartedWindow.IsCompletedSuccessfully);
        Assert.False(afterWindow.IsCompleted);
        Assert.Equal(4, _nativeCalls.Count);
    }

    [Fact]
    public void completed_repeat_uses_new_code_if_native_sends_one_after_all()
    {
        var (_, first) = Verify(PhoneNumberA);
        first.OnCodeSent("vid-a1", "token-a1");
        var (_, repeat) = Verify(PhoneNumberA);

        repeat.OnCodeSent("vid-a2", "token-a2");

        Assert.Equal("vid-a2:654321", GetCredential("654321"));
    }

    [Fact]
    public void completed_repeat_does_not_time_out_or_keep_host()
    {
        var (_, first) = Verify(PhoneNumberA);
        first.OnCodeSent("vid-a1", "token-a1");
        var (task, repeat) = Verify(PhoneNumberA);

        _time.Advance(VerificationTimeout * 2);

        Assert.True(task.IsCompletedSuccessfully);
        Assert.Null(repeat.Host);
    }

    [Fact]
    public void return_to_number_with_native_session_completes_at_once_and_uses_its_code()
    {
        var (_, first) = Verify(PhoneNumberA);
        first.OnCodeSent("vid-a1", "token-a1");
        var (otherTask, other) = Verify(PhoneNumberB);

        var (task, _) = Verify(PhoneNumberA);

        Assert.False(otherTask.IsCompleted);
        Assert.True(task.IsCompletedSuccessfully);
        other.OnCodeSent("vid-b", "token-b");
        Assert.True(otherTask.IsCompletedSuccessfully);
        Assert.Equal("vid-a1:123456", GetCredential("123456"));
    }

    [Fact]
    public void posted_repeat_with_native_session_completes_without_replacing_later_call_for_different_number()
    {
        var (_, first) = Verify(PhoneNumberA);
        first.OnCodeSent("vid-a", "token-a");
        var callOrder = _sut.NextCallOrder();
        var (_, other) = Verify(PhoneNumberB);
        other.OnCodeSent("vid-b", "token-b");

        var task = _sut.Start(PhoneNumberA, _host, (_, _) => { }, callOrder);

        Assert.True(task.IsCompletedSuccessfully);
        Assert.Equal("vid-b:123456", GetCredential("123456"));
    }

    [Fact]
    public void repeat_after_other_number_joins_pending_repeat_and_uses_its_code()
    {
        var (_, first) = Verify(PhoneNumberA);
        first.OnCodeSent("vid-a1", "token-a1");
        first.OnCodeAutoRetrievalTimeOut("vid-a1");
        var (repeatTask, repeat) = Verify(PhoneNumberA);
        var (_, other) = Verify(PhoneNumberB);
        other.OnCodeSent("vid-b", "token-b");

        var task = _sut.Start(PhoneNumberA, _host, (_, _) => throw new InvalidOperationException("not expected"));

        Assert.Same(repeatTask, task);
        Assert.Equal("vid-a1:123456", GetCredential("123456"));
        repeat.OnCodeSent("vid-a2", "token-a2");
        Assert.True(task.IsCompletedSuccessfully);
        Assert.Equal("vid-a2:654321", GetCredential("654321"));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void returning_to_pending_number_joins_its_request_and_uses_its_code(bool otherNumberFails)
    {
        var (firstTask, first) = Verify(PhoneNumberA);
        var (otherTask, other) = Verify(PhoneNumberB);
        var task = _sut.Start(PhoneNumberA, _host, (_, _) => throw new InvalidOperationException("not expected"));
        Assert.Same(firstTask, task);

        first.OnCodeSent("vid-a", "token-a");

        Assert.True(task.IsCompletedSuccessfully);
        Assert.False(otherTask.IsCompleted);
        if(otherNumberFails) {
            other.OnVerificationFailed(new InvalidOperationException("quota exceeded"));
            AssertFaultedWith<InvalidOperationException>(otherTask);
        } else {
            other.OnCodeSent("vid-b", "token-b");
            Assert.True(otherTask.IsCompletedSuccessfully);
        }
        Assert.Equal("vid-a:123456", GetCredential("123456"));
    }

    [Fact]
    public void failure_of_first_request_faults_call_that_returned_to_it_but_no_later_one()
    {
        var failure = new InvalidOperationException("quota exceeded");
        var (_, first) = Verify(PhoneNumberA);
        Verify(PhoneNumberB);
        var (joinedTask, _) = Verify(PhoneNumberA, new object());
        first.OnVerificationFailed(failure);
        Assert.Same(failure, AssertFaultedWith<InvalidOperationException>(joinedTask));

        var (laterTask, _) = Verify(PhoneNumberA);
        first.OnVerificationFailed(failure);

        Assert.False(laterTask.IsCompleted);
    }

    [Fact]
    public void completion_without_code_completes_call_that_returned_to_first_request()
    {
        var (_, first) = Verify(PhoneNumberA);
        Verify(PhoneNumberB);
        var (task, _) = Verify(PhoneNumberA, new object());

        first.OnVerificationCompleted("instant");

        Assert.True(task.IsCompletedSuccessfully);
        Assert.Equal("instant", GetCredential("ignored"));
    }

    [Fact]
    public void stop_of_first_host_lets_call_that_returned_from_another_host_reach_native()
    {
        var (first, request) = Verify(PhoneNumberA);
        Verify(PhoneNumberB);
        var newHost = new object();
        Verify(PhoneNumberA, newHost);
        request.OnHostStopped(_host);

        var (task, retry) = Verify(PhoneNumberA, newHost);

        Assert.Equal(4, _nativeCalls.Count);
        Assert.Same(first, task);
        retry.OnCodeSent("vid-a", "token-a");
        Assert.True(task.IsCompletedSuccessfully);
    }

    [Fact]
    public void ordinary_call_after_other_number_joins_pending_resend()
    {
        var (_, first) = Verify(PhoneNumberA);
        first.OnCodeSent("vid-a1", "token-a1");
        var (resendTask, resend) = Resend(PhoneNumberA);
        Verify(PhoneNumberB);

        var task = _sut.Start(PhoneNumberA, _host, (_, _) => throw new InvalidOperationException("not expected"));

        Assert.Same(resendTask, task);
        resend.OnCodeSent("vid-a2", "token-a2");
        Assert.True(task.IsCompletedSuccessfully);
        Assert.Equal("vid-a2:654321", GetCredential("654321"));
    }

    [Fact]
    public void timeout_of_earlier_request_does_not_end_pending_resend()
    {
        var (_, first) = Verify(PhoneNumberA);
        first.OnCodeSent("vid-a1", "token-a1");
        var (task, resend) = Resend(PhoneNumberA);

        first.OnCodeAutoRetrievalTimeOut("vid-a1");

        Assert.False(task.IsCompleted);
        resend.OnCodeSent("vid-a2", "token-a2");
        Assert.True(task.IsCompletedSuccessfully);
        Assert.Equal("vid-a2:654321", GetCredential("654321"));
    }

    [Fact]
    public void resend_while_ordinary_repeat_is_pending_completes_both()
    {
        var (_, first) = Verify(PhoneNumberA);
        first.OnCodeSent("vid-a1", "token-a1");
        first.OnCodeAutoRetrievalTimeOut("vid-a1");
        var (repeatTask, repeat) = Verify(PhoneNumberA);

        var (resendTask, resend) = Resend(PhoneNumberA);

        Assert.Equal(new[] { false, false, true }, _nativeCalls);
        Assert.False(repeatTask.IsCompleted);
        resend.OnCodeSent("vid-a2", "token-a2");
        Assert.True(repeatTask.IsCompletedSuccessfully);
        Assert.True(resendTask.IsCompletedSuccessfully);
        // a late timeout of the first session must not replace the new code
        repeat.OnCodeAutoRetrievalTimeOut("vid-a1");
        Assert.Equal("vid-a2:654321", GetCredential("654321"));
    }

    [Fact]
    public void timeout_of_first_session_reported_to_repeat_does_not_replace_code_of_resend()
    {
        // the first session's callbacks were dropped, so native reports its end to the attached repeat call
        var (_, first) = Verify(PhoneNumberA);
        first.OnCodeSent("vid-a1", "token-a1");
        first.OnHostStopped(_host);
        var (task, repeat) = Verify(PhoneNumberA);
        var (_, resend) = Resend(PhoneNumberA);

        Assert.True(task.IsCompletedSuccessfully);
        resend.OnCodeSent("vid-a2", "token-a2");
        repeat.OnCodeAutoRetrievalTimeOut("vid-a1");

        Assert.Equal("vid-a2:654321", GetCredential("654321"));
    }

    [Fact]
    public void failed_resend_leaves_ordinary_repeat_pending_until_its_own_code_is_sent()
    {
        var (_, first) = Verify(PhoneNumberA);
        first.OnCodeSent("vid-a1", "token-a1");
        first.OnCodeAutoRetrievalTimeOut("vid-a1");
        var (repeatTask, repeat) = Verify(PhoneNumberA);
        var (resendTask, resend) = Resend(PhoneNumberA);

        resend.OnVerificationFailed(new InvalidOperationException("quota exceeded"));

        AssertFaultedWith<InvalidOperationException>(resendTask);
        Assert.False(repeatTask.IsCompleted);
        var again = _sut.Start(PhoneNumberA, _host, (_, _) => throw new InvalidOperationException("not expected"));
        Assert.Same(repeatTask, again);
        repeat.OnCodeSent("vid-a2", "token-a2");
        Assert.True(repeatTask.IsCompletedSuccessfully);
        Assert.Equal("vid-a2:123456", GetCredential("123456"));
    }

    [Fact]
    public void second_resend_while_pending_starts_another_verification()
    {
        var (_, first) = Verify(PhoneNumberA);
        first.OnCodeSent("vid-a1", "token-a1");
        var (task1, resend1) = Resend(PhoneNumberA);

        var (task2, resend2) = Resend(PhoneNumberA);

        Assert.Equal(new[] { false, true, true }, _nativeCalls);
        resend1.OnCodeSent("vid-a2", "token-a2");
        Assert.True(task1.IsCompletedSuccessfully);
        Assert.False(task2.IsCompleted);
        resend2.OnCodeSent("vid-a3", "token-a3");
        Assert.True(task2.IsCompletedSuccessfully);
        Assert.Equal("vid-a3:123456", GetCredential("123456"));
    }

    [Fact]
    public void other_number_leaves_ordinary_repeat_and_resend_pending()
    {
        var (_, first) = Verify(PhoneNumberA);
        first.OnCodeSent("vid-a1", "token-a1");
        first.OnCodeAutoRetrievalTimeOut("vid-a1");
        var (repeatTask, _) = Verify(PhoneNumberA);
        var (resendTask, resend) = Resend(PhoneNumberA);

        Verify(PhoneNumberB);

        Assert.False(repeatTask.IsCompleted);
        Assert.False(resendTask.IsCompleted);
        resend.OnCodeSent("vid-a2", "token-a2");
        Assert.True(repeatTask.IsCompletedSuccessfully);
        Assert.True(resendTask.IsCompletedSuccessfully);
    }

    [Fact]
    public void posted_resend_starts_after_later_ordinary_call_and_its_code_is_used()
    {
        var (_, first) = Verify(PhoneNumberA);
        first.OnCodeSent("vid-a1", "token-a1");
        var resendOrder = _sut.NextCallOrder();
        var (repeatTask, repeat) = Verify(PhoneNumberA);
        repeat.OnCodeSent("vid-a2", "token-a2");
        Assert.True(repeatTask.IsCompletedSuccessfully);
        Request? resend = null;

        _ = _sut.Start(PhoneNumberA, _host, (x, _) => resend = x, resendOrder, forceResend: true);

        Assert.NotNull(resend);
        resend.OnCodeSent("vid-a3", "token-a3");
        Assert.Equal("vid-a3:123456", GetCredential("123456"));
    }

    [Fact]
    public void posted_resend_does_not_replace_later_call_for_different_number()
    {
        var resendOrder = _sut.NextCallOrder();
        Verify(PhoneNumberA);
        var (_, requestB) = Verify(PhoneNumberB);
        requestB.OnCodeSent("vid-b", "token-b");
        Request? resend = null;

        var task = _sut.Start(PhoneNumberA, _host, (x, _) => resend = x, resendOrder, forceResend: true);

        Assert.NotNull(resend);
        resend.OnCodeSent("vid-a", "token-a");
        Assert.True(task.IsCompletedSuccessfully);
        Assert.Equal("vid-b:123456", GetCredential("123456"));
    }

    [Fact]
    public void stop_of_resend_host_lets_next_call_for_pending_ordinary_request_reach_native()
    {
        // calls for one number can share a native session, and the stop of the resend's host drops its callbacks
        var (task, _) = Verify(PhoneNumberA);
        var resendHost = new object();
        var (_, resend) = Resend(PhoneNumberA, resendHost);
        resend.OnHostStopped(resendHost);
        resend.OnVerificationFailed(new InvalidOperationException("quota exceeded"));

        var (again, retry) = Verify(PhoneNumberA);

        Assert.Equal(new[] { false, true, false }, _nativeCalls);
        Assert.Same(task, again);
        retry.OnCodeSent("vid-a", "token-a");
        Assert.True(task.IsCompletedSuccessfully);
    }

    [Fact]
    public void stop_of_timed_out_request_host_lets_next_call_from_new_host_reach_native()
    {
        // app verification took so long that the first request timed out, and native attached the second call to its session
        var (_, first) = Verify(PhoneNumberA);
        _time.Advance(VerificationTimeout);
        Assert.False(first.NativeSessionEnd.IsCompleted);
        var newHost = new object();
        var (second, _) = Verify(PhoneNumberA, newHost);
        first.OnHostStopped(_host);

        var (third, retry) = Verify(PhoneNumberA, newHost);

        Assert.Equal(new[] { false, false, false }, _nativeCalls);
        Assert.Same(second, third);
        retry.OnCodeSent("vid-a", "token-a");
        Assert.True(third.IsCompletedSuccessfully);
    }

    [Fact]
    public void late_code_of_timed_out_request_completes_pending_call()
    {
        var (timedOut, first) = Verify(PhoneNumberA);
        _time.Advance(VerificationTimeout);
        AssertFaultedWith<TimeoutException>(timedOut);
        var (task, _) = Verify(PhoneNumberA);

        first.OnCodeSent("vid-a", "token-a");

        Assert.True(task.IsCompletedSuccessfully);
        Assert.Equal("vid-a:123456", GetCredential("123456"));
    }

    [Fact]
    public void native_session_ends_with_completion_failure_or_timeout_callback()
    {
        var (_, completed) = Verify(PhoneNumberA);
        completed.OnVerificationCompleted("instant");
        var (_, failed) = Verify(PhoneNumberA);
        failed.OnVerificationFailed(new InvalidOperationException("quota exceeded"));
        var (_, timedOut) = Verify(PhoneNumberA);
        timedOut.OnCodeSent("vid-a", "token-a");
        timedOut.OnCodeAutoRetrievalTimeOut("vid-a");

        Assert.All(new[] { completed, failed, timedOut }, x => Assert.True(x.NativeSessionEnd.IsCompletedSuccessfully));
    }

    [Fact]
    public void resend_token_is_null_before_a_code_and_kept_per_number()
    {
        Assert.Null(_sut.GetResendToken(PhoneNumberA));
        var (_, requestA) = Verify(PhoneNumberA);
        Assert.Null(_sut.GetResendToken(PhoneNumberA));

        requestA.OnCodeSent("vid-a", "token-a");

        Assert.Equal("token-a", _sut.GetResendToken(PhoneNumberA));
        Assert.Null(_sut.GetResendToken(PhoneNumberB));
    }

    [Fact]
    public void failed_resend_keeps_previous_code()
    {
        var (_, first) = Verify(PhoneNumberA);
        first.OnCodeSent("vid-a1", "token-a1");

        var (task, second) = Resend(PhoneNumberA);
        second.OnVerificationFailed(new InvalidOperationException("quota exceeded"));

        AssertFaultedWith<InvalidOperationException>(task);
        Assert.Equal("vid-a1:123456", GetCredential("123456"));
    }

    [Fact]
    public void late_callbacks_from_earlier_request_keep_newer_code()
    {
        var (_, first) = Verify(PhoneNumberA);
        first.OnCodeSent("vid-a1", "token-a1");
        var (_, second) = Resend(PhoneNumberA);
        second.OnCodeSent("vid-a2", "token-a2");

        first.OnCodeAutoRetrievalTimeOut("vid-a1");
        first.OnVerificationCompleted("stale-credential");
        first.OnCodeSent("vid-stale", "token-stale");

        Assert.Equal("vid-a2:123456", GetCredential("123456"));

        // the next resend keeps the newer code too, and ignores its auto-retrieval timeout
        var (task, resend) = Resend(PhoneNumberA);
        Assert.Equal("vid-a2:123456", GetCredential("123456"));
        resend.OnCodeAutoRetrievalTimeOut("vid-a2");
        Assert.False(task.IsCompleted);
    }

    [Fact]
    public void late_code_of_superseded_resend_does_not_replace_newer_code_for_next_resend()
    {
        var (_, sent) = Verify(PhoneNumberA);
        sent.OnCodeSent("vid-a1", "token-a1");
        var (_, superseded) = Resend(PhoneNumberA);
        Verify(PhoneNumberB);
        var (_, newer) = Resend(PhoneNumberA);
        newer.OnCodeSent("vid-a3", "token-a3");
        superseded.OnCodeSent("vid-a2", "token-a2");

        var (task, resend) = Resend(PhoneNumberA);

        Assert.Equal("vid-a3:123456", GetCredential("123456"));
        resend.OnHostStopped(_host);
        var (_, retry) = Verify(PhoneNumberA);
        retry.OnCodeAutoRetrievalTimeOut("vid-a3");
        Assert.False(task.IsCompleted);
    }

    [Fact]
    public void requests_for_different_numbers_finish_independently()
    {
        var (taskA, requestA) = Verify(PhoneNumberA);
        var (taskB, requestB) = Verify(PhoneNumberB);
        Assert.False(taskA.IsCompleted);

        requestA.OnCodeSent("vid-a", "token-a");

        Assert.True(taskA.IsCompletedSuccessfully);
        Assert.False(taskB.IsCompleted);
        // the code for A is the last one sent until B gets its own
        Assert.Equal("vid-a:123456", GetCredential("123456"));
        requestB.OnCodeSent("vid-b", "token-b");
        Assert.Equal("vid-b:123456", GetCredential("123456"));
    }

    [Fact]
    public void requests_for_different_numbers_time_out_independently()
    {
        var (taskA, _) = Verify(PhoneNumberA);
        _time.Advance(VerificationTimeout / 2);
        var (taskB, _) = Verify(PhoneNumberB);

        _time.Advance(VerificationTimeout / 2);

        AssertFaultedWith<TimeoutException>(taskA);
        Assert.False(taskB.IsCompleted);
        _time.Advance(VerificationTimeout / 2);
        AssertFaultedWith<TimeoutException>(taskB);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void code_of_previous_number_stays_usable_when_other_number_fails(bool codeSentBeforeOtherNumber)
    {
        var (_, requestA) = Verify(PhoneNumberA);
        if(codeSentBeforeOtherNumber) {
            requestA.OnCodeSent("vid-a", "token-a");
        }
        var (taskB, requestB) = Verify(PhoneNumberB);
        if(!codeSentBeforeOtherNumber) {
            requestA.OnCodeSent("vid-a", "token-a");
        }
        Assert.Equal("vid-a:123456", GetCredential("123456"));

        requestB.OnVerificationFailed(new InvalidOperationException("invalid phone number"));

        AssertFaultedWith<InvalidOperationException>(taskB);
        Assert.Equal("vid-a:123456", GetCredential("123456"));
    }

    [Fact]
    public void late_timeout_callback_does_not_change_last_sent_code()
    {
        var (_, requestA) = Verify(PhoneNumberA);
        requestA.OnCodeSent("vid-a", "token-a");
        requestA.OnHostStopped(_host);
        _time.Advance(Tracker.NativeSessionReuseWindow);
        var (repeatTask, repeatA) = Verify(PhoneNumberA);
        Assert.False(repeatTask.IsCompleted);
        var (_, requestB) = Verify(PhoneNumberB);
        requestB.OnCodeSent("vid-b", "token-b");
        Verify("+15555550102");

        // attached to the first session, so it repeats that session's ID
        repeatA.OnCodeAutoRetrievalTimeOut("vid-a");

        Assert.Equal("vid-b:123456", GetCredential("123456"));
    }

    [Fact]
    public void callbacks_for_other_number_do_not_change_current_credential()
    {
        var (_, requestA) = Verify(PhoneNumberA);
        requestA.OnCodeSent("vid-a", "token-a");
        var (_, requestB) = Verify(PhoneNumberB);
        requestB.OnCodeSent("vid-b", "token-b");

        requestA.OnCodeAutoRetrievalTimeOut("vid-a");
        requestA.OnVerificationCompleted("account-a");

        Assert.Equal("vid-b:123456", GetCredential("123456"));
    }

    [Fact]
    public void returning_to_earlier_number_passes_no_resend_token()
    {
        var (_, requestA) = Verify(PhoneNumberA);
        Verify(PhoneNumberB);
        // the superseded request's late code still records the number's token
        requestA.OnCodeSent("vid-a", "token-a");

        var (task, _) = Verify(PhoneNumberA);

        Assert.Equal(new[] { false, false, false }, _nativeCalls);
        Assert.Equal("token-a", _sut.GetResendToken(PhoneNumberA));
        Assert.True(task.IsCompletedSuccessfully);
    }

    [Fact]
    public void pending_verification_faults_with_timeout()
    {
        var (task, _) = Verify(PhoneNumberA);

        _time.Advance(VerificationTimeout - TimeSpan.FromTicks(1));
        Assert.False(task.IsCompleted);
        _time.Advance(TimeSpan.FromTicks(1));

        var ex = AssertFaultedWith<TimeoutException>(task);
        Assert.Contains("VerifyPhoneNumberAsync", ex.Message);
        Assert.Throws<InvalidOperationException>(() => GetCredential("123456"));
    }

    [Fact]
    public void request_after_timeout_starts_new_verification()
    {
        var (first, _) = Verify(PhoneNumberA);
        _time.Advance(VerificationTimeout);

        var (second, request) = Verify(PhoneNumberA);
        request.OnCodeSent("vid-a", "token-a");

        Assert.NotSame(first, second);
        Assert.Equal(2, _nativeCalls.Count);
        Assert.True(second.IsCompletedSuccessfully);
    }

    [Fact]
    public void code_sent_after_timeout_is_still_used()
    {
        var (task, request) = Verify(PhoneNumberA);
        _time.Advance(VerificationTimeout);

        request.OnCodeSent("vid-a", "token-a");

        AssertFaultedWith<TimeoutException>(task);
        Assert.Equal("vid-a:123456", GetCredential("123456"));
    }

    [Fact]
    public void completed_request_does_not_time_out_later()
    {
        var (task, request) = Verify(PhoneNumberA);
        request.OnCodeSent("vid-a", "token-a");

        _time.Advance(VerificationTimeout * 2);

        Assert.True(task.IsCompletedSuccessfully);
    }

    [Fact]
    public void timeout_fires_even_if_wall_clock_has_not_reached_due_time()
    {
        // real timers run on the tick count and can fire before GetUtcNow reaches the due time
        var sut = new Tracker(new FrozenWallClock(_time), VerificationTimeout);
        var task = sut.Start(PhoneNumberA, _host, (_, _) => { });

        _time.Advance(VerificationTimeout);

        AssertFaultedWith<TimeoutException>(task);
    }

    [Fact]
    public async Task every_pending_request_times_out_with_system_timers()
    {
        var timeout = TimeSpan.FromMilliseconds(20);
        var random = new Random(1);
        var tasks = new List<Task>();
        for(var i = 0; i < 200; i++) {
            tasks.Add(new Tracker(TimeProvider.System, timeout).Start(PhoneNumberA, _host, (_, _) => { }));
            // stagger the starts so the timers don't all fire in one batch
            var stagger = Stopwatch.StartNew();
            var staggerTicks = random.Next(0, (int) (Stopwatch.Frequency / 1000));
            while(stagger.ElapsedTicks < staggerTicks) {
            }
        }

        var allDone = Task.WhenAll(tasks.Select(x => x.ContinueWith(_ => { }, TaskScheduler.Default)));
        await allDone.WaitAsync(TimeSpan.FromSeconds(30), TestContext.Current.CancellationToken);

        Assert.All(tasks, x => AssertFaultedWith<TimeoutException>(x));
    }

    [Fact]
    public void synchronous_native_failure_keeps_previous_request()
    {
        var (_, requestA) = Verify(PhoneNumberA);
        requestA.OnCodeSent("vid-a", "token-a");

        // the native call throws before it schedules any work
        Assert.Throws<ArgumentException>(() => StartWithSynchronousFailure(""));

        Assert.Equal("vid-a:123456", GetCredential("123456"));
    }

    [Fact]
    public void synchronous_native_failure_does_not_cancel_pending_task()
    {
        var (task, request) = Verify(PhoneNumberA);

        Assert.Throws<ArgumentException>(() => StartWithSynchronousFailure(PhoneNumberB));
        request.OnCodeSent("vid-a", "token-a");

        Assert.True(task.IsCompletedSuccessfully);
        Assert.Equal("vid-a:123456", GetCredential("123456"));
    }

    [Fact]
    public void timeout_callback_without_code_sent_supplies_verification_id()
    {
        var (task, request) = Verify(PhoneNumberA);

        request.OnCodeAutoRetrievalTimeOut("vid-a");

        Assert.True(task.IsCompletedSuccessfully);
        Assert.Equal("vid-a:123456", GetCredential("123456"));
    }

    [Fact]
    public void failure_after_code_sent_does_not_change_completed_task()
    {
        var (task, request) = Verify(PhoneNumberA);
        request.OnCodeSent("vid-a", "token-a");

        request.OnVerificationFailed(new InvalidOperationException("late failure"));

        Assert.True(task.IsCompletedSuccessfully);
        Assert.Equal("vid-a:123456", GetCredential("123456"));
    }

    [Fact]
    public void get_credential_before_verification_throws()
    {
        var ex = Assert.Throws<InvalidOperationException>(() => GetCredential("123456"));

        Assert.Contains("VerifyPhoneNumberAsync", ex.Message);
    }

    [Fact]
    public void get_credential_while_first_verification_is_pending_throws()
    {
        Verify(PhoneNumberA);

        Assert.Throws<InvalidOperationException>(() => GetCredential("123456"));
    }

    [Fact]
    public async Task background_call_during_callback_dispatch_starts_on_callback_thread_without_deadlock()
    {
        using var main = new CallbackThread();
        // stands in for the native session's callback list: locked while a callback is delivered and by an attach
        var nativeCallbackList = new object();
        var dispatching = new ManualResetEventSlim();
        var callUnderWay = new ManualResetEventSlim();
        var startedOnCallbackThread = new List<bool>();
        Request? request = null;
        void StartNative(Request x, bool passResendToken)
        {
            _nativeCalls.Add(passResendToken);
            startedOnCallbackThread.Add(main.IsCurrent);
            // only a start that wasn't handed to the callback thread gets here while the callback is being delivered
            callUnderWay.Set();
            lock(nativeCallbackList) {
                request = x;
            }
        }
        var first = await main.Invoke(() => _sut.Start(PhoneNumberA, _host, StartNative));
        callUnderWay.Reset();

        var dispatch = main.Run(() => {
            lock(nativeCallbackList) {
                dispatching.Set();
                Assert.True(callUnderWay.Wait(OverlapTimeout));
                request!.OnCodeSent("vid-a", "token-a");
            }
        });
        var backgroundStart = Task.Factory.StartNew(() => {
            Assert.True(dispatching.Wait(OverlapTimeout));
            return CallbackThreadStart.Run(
                main.IsCurrent,
                action => {
                    var posted = main.Post(action);
                    callUnderWay.Set();
                    return posted;
                },
                () => _sut.Start(PhoneNumberA, new object(), StartNative)
            );
        }, TestContext.Current.CancellationToken, TaskCreationOptions.DenyChildAttach, TaskScheduler.Default);

        // on a deadlock these time out instead of hanging the run
        var second = await backgroundStart.WaitAsync(OverlapTimeout, TestContext.Current.CancellationToken);
        await dispatch.WaitAsync(OverlapTimeout, TestContext.Current.CancellationToken);
        await first.WaitAsync(OverlapTimeout, TestContext.Current.CancellationToken);
        await main.Run(() => { });

        // the posted start ran on the callback thread after the callback, so it is a new request
        Assert.Equal(new[] { true, true }, startedOnCallbackThread);
        Assert.Equal(new[] { false, false }, _nativeCalls);
        Assert.NotSame(first, second);
        await second.WaitAsync(OverlapTimeout, TestContext.Current.CancellationToken);
        await main.Run(() => request!.OnCodeSent("vid-a2", "token-a2"));
        Assert.Equal("vid-a2:123456", GetCredential("123456"));
    }

    [Fact]
    public async Task background_return_to_earlier_number_during_its_late_callback_dispatch_does_not_deadlock()
    {
        using var main = new CallbackThread();
        var nativeCallbackList = new object();
        var dispatching = new ManualResetEventSlim();
        var callUnderWay = new ManualResetEventSlim();
        var requests = new List<Request>();
        void StartNative(Request x, bool passResendToken)
        {
            _nativeCalls.Add(passResendToken);
            callUnderWay.Set();
            lock(nativeCallbackList) {
                requests.Add(x);
            }
        }
        await main.Run(() => { _ = _sut.Start(PhoneNumberA, _host, StartNative); });
        await main.Run(() => { _ = _sut.Start(PhoneNumberB, _host, StartNative); });
        callUnderWay.Reset();

        var dispatch = main.Run(() => {
            lock(nativeCallbackList) {
                dispatching.Set();
                Assert.True(callUnderWay.Wait(OverlapTimeout));
                // the superseded request's late code
                requests[0].OnCodeSent("vid-a", "token-a");
            }
        });
        var backgroundStart = Task.Factory.StartNew(() => {
            Assert.True(dispatching.Wait(OverlapTimeout));
            return CallbackThreadStart.Run(
                main.IsCurrent,
                action => {
                    var posted = main.Post(action);
                    callUnderWay.Set();
                    return posted;
                },
                () => _sut.Start(PhoneNumberA, _host, StartNative)
            );
        }, TestContext.Current.CancellationToken, TaskCreationOptions.DenyChildAttach, TaskScheduler.Default);

        var back = await backgroundStart.WaitAsync(OverlapTimeout, TestContext.Current.CancellationToken);
        await dispatch.WaitAsync(OverlapTimeout, TestContext.Current.CancellationToken);
        await main.Run(() => { });

        Assert.Equal(new[] { false, false, false }, _nativeCalls);
        await back.WaitAsync(OverlapTimeout, TestContext.Current.CancellationToken);
        Assert.Equal("vid-a:123456", GetCredential("123456"));
    }

    [Fact]
    public void start_on_callback_thread_runs_inline_and_double_tap_returns_same_task()
    {
        Task Start() => CallbackThreadStart.Run(
            isOnCallbackThread: true,
            post: _ => throw new InvalidOperationException("not expected"),
            () => Verify(PhoneNumberA).Task
        );

        var first = Start();
        var second = CallbackThreadStart.Run(
            isOnCallbackThread: true,
            post: _ => throw new InvalidOperationException("not expected"),
            () => _sut.Start(PhoneNumberA, _host, (_, _) => throw new InvalidOperationException("not expected"))
        );

        Assert.Same(first, second);
        Assert.Single(_nativeCalls);
    }

    [Fact]
    public void start_on_callback_thread_throws_synchronous_native_failure()
    {
        Assert.Throws<ArgumentException>(() => {
            _ = CallbackThreadStart.Run(
                isOnCallbackThread: true,
                post: _ => throw new InvalidOperationException("not expected"),
                () => _sut.Start(PhoneNumberA, _host, (_, _) => throw new ArgumentException("native verification failed to start"))
            );
        });
    }

    [Fact]
    public async Task start_off_callback_thread_is_posted_and_ends_like_the_request()
    {
        var posted = new List<Action>();
        Request? request = null;

        var task = CallbackThreadStart.Run(
            isOnCallbackThread: false,
            post: x => {
                posted.Add(x);
                return true;
            },
            () => {
                var (requestTask, x) = Verify(PhoneNumberA);
                request = x;
                return requestTask;
            }
        );

        // nothing runs on the caller's thread
        Assert.Empty(_nativeCalls);
        Assert.False(task.IsCompleted);
        Assert.Single(posted)();
        Assert.Single(_nativeCalls);
        Assert.False(task.IsCompleted);
        request!.OnCodeSent("vid-a", "token-a");
        await task.WaitAsync(OverlapTimeout, TestContext.Current.CancellationToken);
        Assert.Equal("vid-a:123456", GetCredential("123456"));
    }

    [Fact]
    public async Task synchronous_native_failure_of_posted_start_faults_task_and_keeps_previous_request()
    {
        var (_, requestA) = Verify(PhoneNumberA);
        requestA.OnCodeSent("vid-a", "token-a");
        var posted = new List<Action>();

        var task = CallbackThreadStart.Run(
            isOnCallbackThread: false,
            post: x => {
                posted.Add(x);
                return true;
            },
            () => _sut.Start(PhoneNumberB, _host, (_, _) => throw new ArgumentException("native verification failed to start"))
        );
        Assert.Single(posted)();

        await Assert.ThrowsAsync<ArgumentException>(() => task.WaitAsync(OverlapTimeout, TestContext.Current.CancellationToken));
        Assert.Equal("vid-a:123456", GetCredential("123456"));
    }

    [Fact]
    public async Task posted_start_completes_after_later_call_for_different_number()
    {
        var posted = new List<Action>();
        Request? request = null;
        var task = CallbackThreadStart.Run(
            isOnCallbackThread: false,
            post: x => {
                posted.Add(x);
                return true;
            },
            () => {
                var (requestTask, x) = Verify(PhoneNumberA);
                request = x;
                return requestTask;
            }
        );
        Assert.Single(posted)();

        Verify(PhoneNumberB);

        Assert.False(task.IsCompleted);
        request!.OnCodeSent("vid-a", "token-a");
        await task.WaitAsync(OverlapTimeout, TestContext.Current.CancellationToken);
    }

    [Fact]
    public void posted_start_does_not_replace_later_call_for_different_number()
    {
        var callOrder = _sut.NextCallOrder();
        var (taskB, requestB) = Verify(PhoneNumberB);
        requestB.OnCodeSent("vid-b", "token-b");
        Request? requestA = null;

        var taskA = _sut.Start(PhoneNumberA, _host, (x, _) => requestA = x, callOrder);

        Assert.NotNull(requestA);
        Assert.False(taskA.IsCompleted);
        requestA.OnCodeSent("vid-a", "token-a");
        Assert.True(taskA.IsCompletedSuccessfully);
        Assert.True(taskB.IsCompletedSuccessfully);
        Assert.Equal("vid-b:123456", GetCredential("123456"));
    }

    [Fact]
    public void posted_start_joins_earlier_pending_request_without_replacing_later_call_for_different_number()
    {
        var (first, requestA) = Verify(PhoneNumberA);
        var callOrder = _sut.NextCallOrder();
        var (_, requestB) = Verify(PhoneNumberB);

        var task = _sut.Start(PhoneNumberA, _host, (_, _) => throw new InvalidOperationException("not expected"), callOrder);

        Assert.Same(first, task);
        requestA.OnCodeSent("vid-a", "token-a");
        requestB.OnCodeSent("vid-b", "token-b");
        Assert.Equal("vid-b:123456", GetCredential("123456"));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task posted_start_shares_result_of_later_call_for_same_number(bool otherNumberFollows)
    {
        var posted = new List<Action>();
        var first = PostVerify(PhoneNumberA, posted);
        var (_, later) = Verify(PhoneNumberA);
        later.OnCodeSent("vid-a", "token-a");
        if(otherNumberFollows) {
            Verify(PhoneNumberB);
        }
        var nativeCalls = _nativeCalls.Count;

        Assert.Single(posted)();

        await first.WaitAsync(OverlapTimeout, TestContext.Current.CancellationToken);
        Assert.Equal(nativeCalls, _nativeCalls.Count);
        Assert.Equal("vid-a:123456", GetCredential("123456"));
    }

    [Fact]
    public void posted_start_does_not_replace_request_that_a_later_call_joined()
    {
        var (_, requestA) = Verify(PhoneNumberA);
        var callOrder = _sut.NextCallOrder();
        _ = _sut.Start(PhoneNumberA, _host, (_, _) => throw new InvalidOperationException("not expected"));
        Request? requestB = null;

        var taskB = _sut.Start(PhoneNumberB, _host, (x, _) => requestB = x, callOrder);

        Assert.NotNull(requestB);
        requestA.OnCodeSent("vid-a", "token-a");
        requestB.OnCodeSent("vid-b", "token-b");
        Assert.True(taskB.IsCompletedSuccessfully);
        Assert.Equal("vid-a:123456", GetCredential("123456"));
    }

    [Fact]
    public void posted_start_runs_if_later_call_failed_to_start()
    {
        var posted = new List<Action>();
        var task = PostVerify(PhoneNumberA, posted);
        Assert.Throws<ArgumentException>(() => StartWithSynchronousFailure(PhoneNumberB));

        Assert.Single(posted)();

        Assert.Single(_nativeCalls);
        Assert.False(task.IsCompleted);
    }

    [Fact]
    public void posted_start_looks_up_host_and_starts_after_later_call_for_different_number()
    {
        var posted = new List<Action>();
        var lookups = 0;
        var taskA = PostVerifyWithHostLookup(PhoneNumberA, posted, () => {
            lookups++;
            return _host;
        });
        var (taskB, _) = Verify(PhoneNumberB);

        Assert.Single(posted)();

        Assert.Equal(1, lookups);
        Assert.Equal(2, _nativeCalls.Count);
        Assert.False(taskA.IsCompleted);
        Assert.False(taskB.IsCompleted);
    }

    [Fact]
    public async Task posted_start_does_not_look_up_host_after_later_call_for_same_number()
    {
        var posted = new List<Action>();
        var first = PostVerifyWithHostLookup(PhoneNumberA, posted, () => throw new InvalidOperationException("no host"));
        var (_, later) = Verify(PhoneNumberA);

        Assert.Single(posted)();

        Assert.False(first.IsCompleted);
        later.OnCodeSent("vid-a", "token-a");
        await first.WaitAsync(OverlapTimeout, TestContext.Current.CancellationToken);
        Assert.Single(_nativeCalls);
    }

    [Fact]
    public async Task posted_start_that_still_starts_faults_with_host_lookup_failure()
    {
        var posted = new List<Action>();
        var (earlier, _) = Verify(PhoneNumberB);
        var task = PostVerifyWithHostLookup(PhoneNumberA, posted, () => throw new InvalidOperationException("no host"));

        Assert.Single(posted)();

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => task.WaitAsync(OverlapTimeout, TestContext.Current.CancellationToken));
        Assert.Equal("no host", exception.Message);
        Assert.Single(_nativeCalls);
        Assert.False(earlier.IsCompleted);
    }

    [Fact]
    public void posted_resend_looks_up_host_and_starts_after_later_call_for_same_number()
    {
        var posted = new List<Action>();
        var lookups = 0;
        var resend = PostVerifyWithHostLookup(PhoneNumberA, posted, () => {
            lookups++;
            return _host;
        }, forceResend: true);
        var (later, _) = Verify(PhoneNumberA);

        Assert.Single(posted)();

        Assert.Equal(1, lookups);
        Assert.Equal(new[] { false, true }, _nativeCalls);
        Assert.NotSame(later, resend);
    }

    [Fact]
    public void call_is_only_superseded_by_a_later_call_for_its_number_that_started()
    {
        var first = _sut.NextCallOrder();
        Assert.Null(_sut.GetTaskIfSuperseded(PhoneNumberA, first));

        var later = _sut.NextCallOrder();
        Assert.Throws<ArgumentException>(() => StartWithSynchronousFailure(PhoneNumberA, later));
        Assert.Null(_sut.GetTaskIfSuperseded(PhoneNumberA, first));

        Verify(PhoneNumberB);
        Assert.Null(_sut.GetTaskIfSuperseded(PhoneNumberA, first));

        var (task, _) = Verify(PhoneNumberA);
        Assert.Same(task, _sut.GetTaskIfSuperseded(PhoneNumberA, first));
        Assert.Null(_sut.GetTaskIfSuperseded(PhoneNumberA, first, forceResend: true));
        Assert.Null(_sut.GetTaskIfSuperseded(PhoneNumberA, _sut.NextCallOrder()));
    }

    [Fact]
    public async Task start_that_cannot_be_posted_faults_task_without_running()
    {
        var task = CallbackThreadStart.Run(
            isOnCallbackThread: false,
            post: _ => false,
            () => Verify(PhoneNumberA).Task
        );

        await Assert.ThrowsAsync<InvalidOperationException>(() => task.WaitAsync(OverlapTimeout, TestContext.Current.CancellationToken));
        Assert.Empty(_nativeCalls);
    }

    private static void EndNativeSession(Request request, string end)
    {
        switch(end) {
            case "completed":
                request.OnVerificationCompleted("auto-retrieved");
                break;
            case "failed":
                request.OnVerificationFailed(new InvalidOperationException("late failure"));
                break;
            default:
                request.OnCodeAutoRetrievalTimeOut("vid-a1");
                break;
        }
    }

    private (Task Task, Request Request) Resend(string phoneNumber, object? host = null)
    {
        return Verify(phoneNumber, host, forceResend: true);
    }

    private (Task Task, Request Request) Verify(string phoneNumber, object? host = null, bool forceResend = false)
    {
        Request? request = null;
        var task = _sut.Start(phoneNumber, host ?? _host, (x, passResendToken) => {
            request = x;
            _nativeCalls.Add(passResendToken);
        }, forceResend: forceResend);
        return (task, request!);
    }

    // like PhoneNumberAuth for a call from another thread: the call gets its order before it is posted
    private Task PostVerify(string phoneNumber, List<Action> posted)
    {
        var callOrder = _sut.NextCallOrder();
        return CallbackThreadStart.Run(
            isOnCallbackThread: false,
            post: x => {
                posted.Add(x);
                return true;
            },
            () => _sut.Start(phoneNumber, _host, (_, passResendToken) => _nativeCalls.Add(passResendToken), callOrder)
        );
    }

    // like PhoneNumberAuth: the host (there the activity) is only looked up if the posted call still starts
    private Task PostVerifyWithHostLookup(
        string phoneNumber,
        List<Action> posted,
        Func<object> getHost,
        bool forceResend = false)
    {
        var callOrder = _sut.NextCallOrder();
        return CallbackThreadStart.Run(
            isOnCallbackThread: false,
            post: x => {
                posted.Add(x);
                return true;
            },
            () => _sut.GetTaskIfSuperseded(phoneNumber, callOrder, forceResend)
                ?? _sut.Start(phoneNumber, getHost(), (_, passResendToken) => _nativeCalls.Add(passResendToken), callOrder, forceResend)
        );
    }

    private void StartWithSynchronousFailure(string phoneNumber, long? callOrder = null)
    {
        _ = _sut.Start(
            phoneNumber,
            _host,
            (_, _) => throw new ArgumentException("native verification failed to start"),
            callOrder);
    }

    private string GetCredential(string verificationCode)
    {
        return _sut.GetCredential(verificationCode, (id, code) => $"{id}:{code}");
    }

    private sealed class FrozenWallClock : TimeProvider
    {
        private readonly FakeTimeProvider _timers;
        private readonly DateTimeOffset _now;

        public FrozenWallClock(FakeTimeProvider timers)
        {
            _timers = timers;
            _now = timers.GetUtcNow();
        }

        public override DateTimeOffset GetUtcNow() => _now;

        public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
        {
            return _timers.CreateTimer(callback, state, dueTime, period);
        }
    }

    /// <summary>
    /// Timers that only fire on request, also after they were disposed, like a system timer whose callback was already
    /// running.
    /// </summary>
    private sealed class ManualTimeProvider : TimeProvider
    {
        public List<ManualTimer> Created { get; } = new();

        public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
        {
            var timer = new ManualTimer(() => callback(state));
            Created.Add(timer);
            return timer;
        }
    }

    private sealed class ManualTimer : ITimer
    {
        private readonly Action _callback;

        public ManualTimer(Action callback)
        {
            _callback = callback;
        }

        public bool IsDisposed { get; private set; }

        public void Fire() => _callback();

        public bool Change(TimeSpan dueTime, TimeSpan period) => !IsDisposed;

        public void Dispose() => IsDisposed = true;

        public ValueTask DisposeAsync()
        {
            Dispose();
            return ValueTask.CompletedTask;
        }
    }

    /// <summary>
    /// A thread that runs posted work in order, like Android's main looper.
    /// </summary>
    private sealed class CallbackThread : IDisposable
    {
        private readonly System.Collections.Concurrent.BlockingCollection<Action> _queue = new();
        private readonly Thread _thread;

        public CallbackThread()
        {
            _thread = new Thread(() => {
                foreach(var action in _queue.GetConsumingEnumerable()) {
                    action();
                }
            }) { IsBackground = true };
            _thread.Start();
        }

        public bool IsCurrent => Thread.CurrentThread == _thread;

        public bool Post(Action action)
        {
            _queue.Add(action);
            return true;
        }

        public Task Run(Action action)
        {
            return Invoke(() => {
                action();
                return true;
            });
        }

        public Task<T> Invoke<T>(Func<T> function)
        {
            var completion = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
            Post(() => {
                try {
                    completion.SetResult(function());
                } catch(Exception e) {
                    completion.SetException(e);
                }
            });
            return completion.Task;
        }

        public void Dispose() => _queue.CompleteAdding();
    }

    private static TException AssertFaultedWith<TException>(Task task) where TException : Exception
    {
        // checked synchronously so a regression fails the test instead of hanging it
        Assert.True(task.IsFaulted, $"Expected a faulted task, but it is {task.Status}.");
        return Assert.IsType<TException>(task.Exception!.InnerException);
    }
}