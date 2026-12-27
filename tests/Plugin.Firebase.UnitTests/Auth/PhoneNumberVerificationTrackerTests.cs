using System.Diagnostics;
using Microsoft.Extensions.Time.Testing;
using Plugin.Firebase.Auth.Internal;
using Tracker = Plugin.Firebase.Auth.Internal.PhoneNumberVerificationTracker<string, string>;
using Verification = Plugin.Firebase.Auth.Internal.PhoneNumberVerificationTracker<string, string>.Verification;

namespace Plugin.Firebase.UnitTests.Auth;

public class PhoneNumberVerificationTrackerTests
{
    private const string PhoneNumberA = "+15555550100";
    private const string PhoneNumberB = "+15555550101";
    private static readonly TimeSpan VerificationTimeout = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan OverlapTimeout = TimeSpan.FromSeconds(10);

    private readonly FakeTimeProvider _time = new();
    // one entry per native call: whether it passes a resend token
    private readonly List<bool> _nativeCalls = new();
    private readonly Tracker _sut;

    public PhoneNumberVerificationTrackerTests()
    {
        _sut = new Tracker(_time, VerificationTimeout);
    }

    [Fact]
    public void code_sent_completes_task_with_token_and_credential_uses_verification_id_and_code()
    {
        var (task, callbacks) = Verify(PhoneNumberA);
        Assert.False(task.IsCompleted);

        callbacks.OnCodeSent("vid-a", "token-a");

        Assert.Equal("token-a", AssertResult(task));
        Assert.Equal("vid-a:123456", GetCredential("123456"));
    }

    [Fact]
    public void verification_failure_faults_task_with_reported_exception()
    {
        var failure = new InvalidOperationException("invalid phone number");
        var (task, callbacks) = Verify(PhoneNumberA);

        callbacks.OnVerificationFailed(failure);

        Assert.Same(failure, AssertFaultedWith<InvalidOperationException>(task));
        Assert.Throws<InvalidOperationException>(() => GetCredential("123456"));
    }

    [Fact]
    public void verification_completed_without_code_gives_credential_until_next_call()
    {
        var (task, callbacks) = Verify(PhoneNumberA);

        callbacks.OnVerificationCompleted("instant");

        Assert.Null(AssertResult(task));
        Assert.Equal("instant", GetCredential("ignored"));
        Assert.Equal("instant", GetCredential("ignored"));

        Verify(PhoneNumberA);

        Assert.Throws<InvalidOperationException>(() => GetCredential("ignored"));
    }

    [Fact]
    public void auto_retrieval_after_code_sent_keeps_using_verification_id_and_code()
    {
        var (task, callbacks) = Verify(PhoneNumberA);
        callbacks.OnCodeSent("vid-a", "token-a");

        callbacks.OnVerificationCompleted("auto-retrieved");

        Assert.Equal("token-a", AssertResult(task));
        Assert.Equal("vid-a:123456", GetCredential("123456"));
    }

    [Fact]
    public void timeout_callback_without_code_sent_supplies_verification_id()
    {
        // the callbacks that got the sent code were dropped
        var (task, callbacks) = Verify(PhoneNumberA);

        callbacks.OnCodeAutoRetrievalTimeOut("vid-a");

        Assert.Null(AssertResult(task));
        Assert.Equal("vid-a:123456", GetCredential("123456"));
    }

    [Fact]
    public void failure_after_code_sent_does_not_change_completed_task()
    {
        var (task, callbacks) = Verify(PhoneNumberA);
        callbacks.OnCodeSent("vid-a", "token-a");

        callbacks.OnVerificationFailed(new InvalidOperationException("late failure"));

        Assert.True(task.IsCompletedSuccessfully);
        Assert.Equal("vid-a:123456", GetCredential("123456"));
    }

    [Fact]
    public void repeat_call_while_pending_reaches_native_and_shares_task()
    {
        var (first, _) = Verify(PhoneNumberA);

        var (second, _) = Verify(PhoneNumberA);

        Assert.Equal(new[] { false, false }, _nativeCalls);
        Assert.Same(first, second);
        Assert.False(first.IsCompleted);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void callbacks_of_either_call_complete_pending_verification(bool nativeDroppedEarlierCallbacks)
    {
        var (task, earlier) = Verify(PhoneNumberA);
        var (_, later) = Verify(PhoneNumberA);

        (nativeDroppedEarlierCallbacks ? later : earlier).OnCodeSent("vid-a", "token-a");

        Assert.Equal("token-a", AssertResult(task));
        Assert.Equal("vid-a:123456", GetCredential("123456"));
    }

    [Fact]
    public void repeat_call_after_code_sent_reaches_native_and_returns_completed_task()
    {
        var (first, callbacks) = Verify(PhoneNumberA);
        callbacks.OnCodeSent("vid-a", "token-a");

        var (second, _) = Verify(PhoneNumberA);

        // no resend token: native joins the call to the verification it has and sends nothing
        Assert.Equal(new[] { false, false }, _nativeCalls);
        Assert.Same(first, second);
        Assert.Equal("token-a", AssertResult(second));
        Assert.Equal("vid-a:123456", GetCredential("123456"));
    }

    [Fact]
    public void repeat_call_after_code_sent_does_not_time_out()
    {
        var (_, callbacks) = Verify(PhoneNumberA);
        callbacks.OnCodeSent("vid-a", "token-a");
        var (task, _) = Verify(PhoneNumberA);

        _time.Advance(VerificationTimeout * 2);

        Assert.True(task.IsCompletedSuccessfully);
    }

    [Theory]
    [InlineData("completed")]
    [InlineData("failed")]
    [InlineData("timed out")]
    public void call_after_reported_end_starts_new_verification_and_reports_its_result(string end)
    {
        var (first, callbacks) = Verify(PhoneNumberA);
        callbacks.OnCodeSent("vid-a1", "token-a1");
        End(callbacks, end);
        var failure = new InvalidOperationException("quota exceeded");

        var (second, next) = Verify(PhoneNumberA);

        Assert.NotSame(first, second);
        Assert.False(second.IsCompleted);
        // until a new code is sent, the previous one stays usable
        Assert.Equal("vid-a1:123456", GetCredential("123456"));
        next.OnVerificationFailed(failure);
        Assert.Same(failure, AssertFaultedWith<InvalidOperationException>(second));
        Assert.Equal("vid-a1:123456", GetCredential("123456"));
    }

    [Theory]
    [InlineData("completed")]
    [InlineData("failed")]
    [InlineData("timed out")]
    public void end_reported_to_joined_call_starts_new_verification_for_next_call(string end)
    {
        // native dropped the first call's callbacks, so it reports the end to the joined call's
        var (_, first) = Verify(PhoneNumberA);
        first.OnCodeSent("vid-a1", "token-a1");
        var (joined, callbacks) = Verify(PhoneNumberA);

        End(callbacks, end);

        Assert.True(joined.IsCompletedSuccessfully);
        Assert.Equal("vid-a1:123456", GetCredential("123456"));
        var (task, next) = Verify(PhoneNumberA);
        Assert.False(task.IsCompleted);
        next.OnCodeSent("vid-a2", "token-a2");
        Assert.Equal("token-a2", AssertResult(task));
        Assert.Equal("vid-a2:654321", GetCredential("654321"));
    }

    [Fact]
    public void new_code_reported_to_joined_call_is_used()
    {
        // native gave up the verification without reporting its end, so the joined call started a new one
        var (_, first) = Verify(PhoneNumberA);
        first.OnCodeSent("vid-a1", "token-a1");
        var (task, callbacks) = Verify(PhoneNumberA);

        callbacks.OnCodeSent("vid-a2", "token-a2");

        Assert.True(task.IsCompletedSuccessfully);
        Assert.Equal("vid-a2:654321", GetCredential("654321"));
    }

    [Fact]
    public void failure_reported_to_joined_call_after_code_sent_is_not_reported_but_next_call_waits()
    {
        // The accepted cost of not guessing when native gives up a verification: this failure belongs to a
        // verification native started for the joined call, whose task had already completed.
        var (_, first) = Verify(PhoneNumberA);
        first.OnCodeSent("vid-a1", "token-a1");
        var (joined, callbacks) = Verify(PhoneNumberA);

        callbacks.OnVerificationFailed(new InvalidOperationException("quota exceeded"));

        Assert.True(joined.IsCompletedSuccessfully);
        var (next, _) = Verify(PhoneNumberA);
        Assert.False(next.IsCompleted);
    }

    [Fact]
    public void duplicate_end_callbacks_are_ignored()
    {
        var (_, first) = Verify(PhoneNumberA);
        first.OnCodeSent("vid-a1", "token-a1");
        first.OnCodeAutoRetrievalTimeOut("vid-a1");
        var (task, _) = Verify(PhoneNumberA);

        first.OnCodeAutoRetrievalTimeOut("vid-a1");
        first.OnVerificationFailed(new InvalidOperationException("late failure"));

        // the new verification is still the one the next call joins
        var (again, _) = Verify(PhoneNumberA);
        Assert.Same(task, again);
        Assert.False(task.IsCompleted);
    }

    [Fact]
    public void call_after_credential_was_used_starts_new_verification_for_every_number()
    {
        // native forgets all its verifications when a phone credential is used
        var (firstA, callbacksA) = Verify(PhoneNumberA);
        callbacksA.OnCodeSent("vid-a1", "token-a1");
        var (firstB, callbacksB) = Verify(PhoneNumberB);
        callbacksB.OnCodeSent("vid-b1", "token-b1");

        _sut.OnCredentialUsed();

        var (secondB, _) = Verify(PhoneNumberB);
        var (secondA, nextA) = Verify(PhoneNumberA);
        Assert.NotSame(firstA, secondA);
        Assert.NotSame(firstB, secondB);
        Assert.False(secondA.IsCompleted);
        Assert.False(secondB.IsCompleted);
        nextA.OnVerificationFailed(new InvalidOperationException("quota exceeded"));
        AssertFaultedWith<InvalidOperationException>(secondA);
    }

    [Fact]
    public void pending_verification_keeps_its_callbacks_after_credential_was_used()
    {
        var (_, callbacksA) = Verify(PhoneNumberA);
        callbacksA.OnCodeSent("vid-a", "token-a");
        var (pending, callbacksB) = Verify(PhoneNumberB);

        _sut.OnCredentialUsed();
        callbacksB.OnCodeSent("vid-b", "token-b");

        Assert.Equal("token-b", AssertResult(pending));
        Assert.Equal("vid-b:123456", GetCredential("123456"));
    }

    [Fact]
    public void resend_starts_new_verification_and_previous_code_stays_usable_until_new_code()
    {
        var (first, callbacks) = Verify(PhoneNumberA);
        callbacks.OnCodeSent("vid-a1", "token-a1");

        var (task, resend) = Resend(PhoneNumberA);

        Assert.Equal(new[] { false, true }, _nativeCalls);
        Assert.NotSame(first, task);
        Assert.False(task.IsCompleted);
        Assert.Equal("vid-a1:123456", GetCredential("123456"));

        resend.OnCodeSent("vid-a2", "token-a2");

        Assert.Equal("token-a2", AssertResult(task));
        Assert.Equal("vid-a2:654321", GetCredential("654321"));
    }

    [Fact]
    public void failed_resend_faults_its_task_and_keeps_previous_code()
    {
        var (_, callbacks) = Verify(PhoneNumberA);
        callbacks.OnCodeSent("vid-a1", "token-a1");
        var (task, resend) = Resend(PhoneNumberA);

        resend.OnVerificationFailed(new InvalidOperationException("quota exceeded"));

        AssertFaultedWith<InvalidOperationException>(task);
        Assert.Equal("vid-a1:123456", GetCredential("123456"));
    }

    [Fact]
    public void call_without_token_while_resend_is_pending_joins_the_resend()
    {
        var (_, callbacks) = Verify(PhoneNumberA);
        callbacks.OnCodeSent("vid-a1", "token-a1");
        var (resendTask, resend) = Resend(PhoneNumberA);

        var (task, _) = Verify(PhoneNumberA);

        Assert.Equal(new[] { false, true, false }, _nativeCalls);
        Assert.Same(resendTask, task);
        resend.OnCodeSent("vid-a2", "token-a2");
        Assert.Equal("token-a2", AssertResult(task));
    }

    [Fact]
    public void second_resend_while_pending_starts_another_verification()
    {
        var (_, callbacks) = Verify(PhoneNumberA);
        callbacks.OnCodeSent("vid-a1", "token-a1");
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

    [Theory]
    [InlineData("completed")]
    [InlineData("failed")]
    [InlineData("timed out")]
    public void end_of_earlier_verification_does_not_end_pending_resend(string end)
    {
        var (_, first) = Verify(PhoneNumberA);
        first.OnCodeSent("vid-a1", "token-a1");
        var (task, resend) = Resend(PhoneNumberA);

        End(first, end);

        Assert.False(task.IsCompleted);
        // a call without a token still joins the pending resend
        var (joined, _) = Verify(PhoneNumberA);
        Assert.Same(task, joined);
        resend.OnCodeSent("vid-a2", "token-a2");
        Assert.True(task.IsCompletedSuccessfully);
        Assert.Equal("vid-a2:654321", GetCredential("654321"));
    }

    [Theory]
    [InlineData("completed")]
    [InlineData("failed")]
    [InlineData("timed out")]
    public void end_of_earlier_verification_after_resend_code_starts_new_verification_for_next_call(string end)
    {
        // native forgets the number when any of its verifications ends
        var (_, first) = Verify(PhoneNumberA);
        first.OnCodeSent("vid-a1", "token-a1");
        var (resendTask, resend) = Resend(PhoneNumberA);
        resend.OnCodeSent("vid-a2", "token-a2");

        End(first, end);

        var (task, _) = Verify(PhoneNumberA);
        Assert.NotSame(resendTask, task);
        Assert.False(task.IsCompleted);
        Assert.Equal("vid-a2:654321", GetCredential("654321"));
    }

    [Fact]
    public void timeout_of_earlier_verification_reported_to_call_joined_to_resend_does_not_end_the_resend()
    {
        // native joined the call to the earlier verification, because the resend hadn't reached it yet
        var (_, first) = Verify(PhoneNumberA);
        first.OnCodeSent("vid-a1", "token-a1");
        var (task, resend) = Resend(PhoneNumberA);
        var (_, joined) = Verify(PhoneNumberA);

        joined.OnCodeAutoRetrievalTimeOut("vid-a1");

        Assert.False(task.IsCompleted);
        resend.OnVerificationFailed(new InvalidOperationException("quota exceeded"));
        AssertFaultedWith<InvalidOperationException>(task);
        Assert.Equal("vid-a1:123456", GetCredential("123456"));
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
    public void late_callbacks_of_earlier_verification_keep_newer_code()
    {
        var (_, first) = Verify(PhoneNumberA);
        first.OnCodeSent("vid-a1", "token-a1");
        var (_, resend) = Resend(PhoneNumberA);
        resend.OnCodeSent("vid-a2", "token-a2");

        first.OnCodeSent("vid-stale", "token-stale");
        first.OnVerificationCompleted("stale-credential");

        Assert.Equal("vid-a2:123456", GetCredential("123456"));
    }

    [Fact]
    public void late_completion_of_timed_out_verification_does_not_replace_newer_code()
    {
        var (_, first) = Verify(PhoneNumberA);
        _time.Advance(VerificationTimeout);
        var (_, second) = Verify(PhoneNumberA);
        second.OnCodeSent("vid-a2", "token-a2");

        first.OnVerificationCompleted("stale-credential");

        Assert.Equal("vid-a2:123456", GetCredential("123456"));
    }

    [Fact]
    public void code_sent_after_instant_credential_replaces_it()
    {
        var (_, callbacks) = Verify(PhoneNumberA);
        callbacks.OnVerificationCompleted("instant");
        var (_, next) = Verify(PhoneNumberA);

        next.OnCodeSent("vid-a", "token-a");

        Assert.Equal("vid-a:123456", GetCredential("123456"));
    }

    [Fact]
    public void call_for_other_number_does_not_change_pending_task()
    {
        var (taskA, callbacksA) = Verify(PhoneNumberA);

        var (taskB, _) = Verify(PhoneNumberB);

        Assert.False(taskA.IsCompleted);
        Assert.False(taskB.IsCompleted);
        callbacksA.OnCodeSent("vid-a", "token-a");
        Assert.True(taskA.IsCompletedSuccessfully);
        Assert.False(taskB.IsCompleted);
    }

    [Fact]
    public void credential_uses_code_of_latest_calls_number()
    {
        var (_, callbacksA) = Verify(PhoneNumberA);
        callbacksA.OnCodeSent("vid-a", "token-a");
        var (_, callbacksB) = Verify(PhoneNumberB);
        callbacksB.OnCodeSent("vid-b", "token-b");

        Assert.Equal("vid-b:123456", GetCredential("123456"));

        callbacksA.OnCodeAutoRetrievalTimeOut("vid-a");
        callbacksA.OnVerificationCompleted("account-a");
        Assert.Equal("vid-b:123456", GetCredential("123456"));

        Verify(PhoneNumberA);
        Assert.Equal("vid-a:123456", GetCredential("123456"));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void credential_uses_last_code_sent_while_latest_calls_number_has_none(bool otherNumberFails)
    {
        var (_, callbacksA) = Verify(PhoneNumberA);
        callbacksA.OnCodeSent("vid-a", "token-a");

        var (_, callbacksB) = Verify(PhoneNumberB);
        if(otherNumberFails) {
            callbacksB.OnVerificationFailed(new InvalidOperationException("invalid phone number"));
        }

        Assert.Equal("vid-a:123456", GetCredential("123456"));
    }

    [Fact]
    public void instant_credential_of_other_number_is_not_used()
    {
        var (_, callbacksA) = Verify(PhoneNumberA);
        callbacksA.OnVerificationCompleted("instant-a");
        var (_, callbacksB) = Verify(PhoneNumberB);
        callbacksB.OnCodeSent("vid-b", "token-b");

        Assert.Equal("vid-b:123456", GetCredential("123456"));
    }

    [Fact]
    public void return_to_number_with_pending_verification_joins_it()
    {
        var (first, callbacks) = Verify(PhoneNumberA);
        Verify(PhoneNumberB);

        var (last, _) = Verify(PhoneNumberA);

        Assert.Same(first, last);
        callbacks.OnCodeSent("vid-a", "token-a");
        Assert.True(last.IsCompletedSuccessfully);
        Assert.Equal("vid-a:123456", GetCredential("123456"));
    }

    [Fact]
    public void call_made_earlier_but_started_later_does_not_become_the_latest_number()
    {
        var earlier = _sut.NextCallOrder();
        var (_, callbacksB) = Verify(PhoneNumberB);
        callbacksB.OnCodeSent("vid-b", "token-b");

        Verification? callbacksA = null;
        _ = _sut.Start(PhoneNumberA, forceResend: false, x => callbacksA = x, earlier);
        callbacksA!.OnCodeSent("vid-a", "token-a");

        Assert.Equal("vid-b:123456", GetCredential("123456"));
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
    public void call_after_timeout_gets_new_task()
    {
        var (first, _) = Verify(PhoneNumberA);
        _time.Advance(VerificationTimeout);

        var (second, callbacks) = Verify(PhoneNumberA);
        callbacks.OnCodeSent("vid-a", "token-a");

        Assert.NotSame(first, second);
        Assert.Equal(2, _nativeCalls.Count);
        Assert.True(second.IsCompletedSuccessfully);
    }

    [Fact]
    public void code_sent_after_timeout_is_still_used()
    {
        var (task, callbacks) = Verify(PhoneNumberA);
        _time.Advance(VerificationTimeout);

        callbacks.OnCodeSent("vid-a", "token-a");

        AssertFaultedWith<TimeoutException>(task);
        Assert.Equal("vid-a:123456", GetCredential("123456"));
    }

    [Fact]
    public void late_code_of_timed_out_verification_completes_pending_call()
    {
        // native still runs the verification and joins the new call to it, behind the first call's callbacks
        var (_, first) = Verify(PhoneNumberA);
        _time.Advance(VerificationTimeout);
        var (task, _) = Verify(PhoneNumberA);

        first.OnCodeSent("vid-a", "token-a");

        Assert.Equal("token-a", AssertResult(task));
        Assert.Equal("vid-a:123456", GetCredential("123456"));
    }

    [Fact]
    public void late_failure_of_timed_out_verification_faults_pending_call()
    {
        var (_, first) = Verify(PhoneNumberA);
        _time.Advance(VerificationTimeout);
        var (task, _) = Verify(PhoneNumberA);

        first.OnVerificationFailed(new InvalidOperationException("quota exceeded"));

        AssertFaultedWith<InvalidOperationException>(task);
        var (next, _) = Verify(PhoneNumberA);
        Assert.NotSame(task, next);
        Assert.False(next.IsCompleted);
    }

    [Fact]
    public void call_after_late_code_of_timed_out_verification_completes_at_once()
    {
        var (_, first) = Verify(PhoneNumberA);
        _time.Advance(VerificationTimeout);
        first.OnCodeSent("vid-a", "token-a");

        var (task, _) = Verify(PhoneNumberA);

        Assert.Equal("token-a", AssertResult(task));
        // the end of the verification still starts a new one for the next call
        first.OnCodeAutoRetrievalTimeOut("vid-a");
        var (next, _) = Verify(PhoneNumberA);
        Assert.False(next.IsCompleted);
    }

    [Fact]
    public void resend_after_timeout_does_not_take_over_late_callbacks()
    {
        var (_, old) = Verify(PhoneNumberA);
        old.OnCodeSent("vid-a1", "token-a1");
        old.OnCodeAutoRetrievalTimeOut("vid-a1");
        var (_, timedOut) = Verify(PhoneNumberA);
        _time.Advance(VerificationTimeout);
        var (task, _) = Resend(PhoneNumberA);

        timedOut.OnVerificationFailed(new InvalidOperationException("late failure"));

        Assert.False(task.IsCompleted);
    }

    [Fact]
    public void synchronous_native_failure_after_timeout_leaves_late_callbacks_with_timed_out_verification()
    {
        var (_, first) = Verify(PhoneNumberA);
        _time.Advance(VerificationTimeout);
        Assert.Throws<ArgumentException>(() => StartWithSynchronousFailure(PhoneNumberA));

        first.OnCodeSent("vid-a", "token-a");

        var (task, _) = Verify(PhoneNumberA);
        Assert.Equal("token-a", AssertResult(task));
    }

    [Fact]
    public void completed_verification_does_not_time_out_later()
    {
        var (task, callbacks) = Verify(PhoneNumberA);
        callbacks.OnCodeSent("vid-a", "token-a");

        _time.Advance(VerificationTimeout * 2);

        Assert.True(task.IsCompletedSuccessfully);
    }

    [Fact]
    public void repeat_call_while_pending_restarts_timeout()
    {
        var (task, _) = Verify(PhoneNumberA);
        _time.Advance(VerificationTimeout - TimeSpan.FromSeconds(1));

        Verify(PhoneNumberA);

        _time.Advance(VerificationTimeout - TimeSpan.FromSeconds(1));
        Assert.False(task.IsCompleted);
        _time.Advance(TimeSpan.FromSeconds(1));
        AssertFaultedWith<TimeoutException>(task);
    }

    [Fact]
    public void timeout_callback_already_running_during_repeat_call_does_not_end_it()
    {
        var timers = new ManualTimeProvider();
        var sut = new Tracker(timers, VerificationTimeout);
        var task = sut.Start(PhoneNumberA, forceResend: false, _ => { });
        _ = sut.Start(PhoneNumberA, forceResend: false, _ => { });

        // the replaced timer's callback was already running when it was disposed
        timers.Created[0].Fire();

        Assert.False(task.IsCompleted);
        timers.Created[1].Fire();
        AssertFaultedWith<TimeoutException>(task);
    }

    [Fact]
    public void timeout_fires_even_if_wall_clock_has_not_reached_due_time()
    {
        // real timers run on the tick count and can fire before GetUtcNow reaches the due time
        var sut = new Tracker(new FrozenWallClock(_time), VerificationTimeout);
        var task = sut.Start(PhoneNumberA, forceResend: false, _ => { });

        _time.Advance(VerificationTimeout);

        AssertFaultedWith<TimeoutException>(task);
    }

    [Fact]
    public async Task every_pending_verification_times_out_with_system_timers()
    {
        var timeout = TimeSpan.FromMilliseconds(20);
        var random = new Random(1);
        var tasks = new List<Task>();
        for(var i = 0; i < 200; i++) {
            tasks.Add(new Tracker(TimeProvider.System, timeout).Start(PhoneNumberA, forceResend: false, _ => { }));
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
    public void synchronous_native_failure_of_first_call_changes_nothing()
    {
        var (_, callbacksA) = Verify(PhoneNumberA);
        callbacksA.OnCodeSent("vid-a", "token-a");

        // the native call throws before it schedules any work
        Assert.Throws<ArgumentException>(() => StartWithSynchronousFailure(""));

        Assert.Equal("vid-a:123456", GetCredential("123456"));
        var (task, _) = Verify("");
        Assert.False(task.IsCompleted);
    }

    [Fact]
    public void synchronous_native_failure_of_repeat_call_keeps_pending_verification()
    {
        var (task, callbacks) = Verify(PhoneNumberA);

        Assert.Throws<ArgumentException>(() => StartWithSynchronousFailure(PhoneNumberA));
        callbacks.OnCodeSent("vid-a", "token-a");

        Assert.True(task.IsCompletedSuccessfully);
        var (again, _) = Verify(PhoneNumberA);
        Assert.Same(task, again);
    }

    [Fact]
    public void synchronous_native_failure_of_resend_keeps_current_verification_and_credential()
    {
        var (task, callbacks) = Verify(PhoneNumberA);
        callbacks.OnVerificationCompleted("instant");
        var (current, _) = Verify(PhoneNumberA);

        Assert.Throws<ArgumentException>(() => {
            _ = _sut.Start(PhoneNumberA, forceResend: true, _ => throw new ArgumentException("failed to start"));
        });

        var (again, _) = Verify(PhoneNumberA);
        Assert.Same(current, again);
        Assert.NotSame(task, again);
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

        var ex = Assert.Throws<InvalidOperationException>(() => GetCredential("123456"));

        Assert.Contains("verification ID", ex.Message);
    }

    [Fact]
    public async Task background_call_during_callback_dispatch_starts_on_callback_thread_without_deadlock()
    {
        using var main = new CallbackThread();
        // stands in for the native verification's callback list: locked while a callback is delivered and by a join
        var nativeCallbackList = new object();
        var dispatching = new ManualResetEventSlim();
        var callUnderWay = new ManualResetEventSlim();
        var startedOnCallbackThread = new List<bool>();
        Verification? callbacks = null;
        void StartNative(Verification x)
        {
            startedOnCallbackThread.Add(main.IsCurrent);
            // only a start that wasn't handed to the callback thread gets here while the callback is being delivered
            callUnderWay.Set();
            lock(nativeCallbackList) {
                callbacks = x;
            }
        }
        var first = await main.Invoke(() => _sut.Start(PhoneNumberA, forceResend: false, StartNative));
        callUnderWay.Reset();

        var dispatch = main.Run(() => {
            lock(nativeCallbackList) {
                dispatching.Set();
                Assert.True(callUnderWay.Wait(OverlapTimeout));
                callbacks!.OnCodeSent("vid-a", "token-a");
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
                () => _sut.Start(PhoneNumberA, forceResend: false, StartNative)
            );
        }, TestContext.Current.CancellationToken, TaskCreationOptions.DenyChildAttach, TaskScheduler.Default);

        // on a deadlock these time out instead of hanging the run
        var second = await backgroundStart.WaitAsync(OverlapTimeout, TestContext.Current.CancellationToken);
        await dispatch.WaitAsync(OverlapTimeout, TestContext.Current.CancellationToken);
        Assert.Equal("token-a", await first.WaitAsync(OverlapTimeout, TestContext.Current.CancellationToken));
        Assert.Equal("token-a", await second.WaitAsync(OverlapTimeout, TestContext.Current.CancellationToken));

        Assert.Equal(new[] { true, true }, startedOnCallbackThread);
    }

    [Fact]
    public void start_on_callback_thread_runs_inline()
    {
        var posted = new List<Action>();

        var task = CallbackThreadStart.Run(
            isOnCallbackThread: true,
            post: x => {
                posted.Add(x);
                return true;
            },
            () => Verify(PhoneNumberA).Task
        );

        Assert.Empty(posted);
        Assert.Single(_nativeCalls);
        Assert.False(task.IsCompleted);
    }

    [Fact]
    public void start_on_callback_thread_throws_synchronous_native_failure()
    {
        Assert.Throws<ArgumentException>(() => {
            _ = CallbackThreadStart.Run<string?>(
                isOnCallbackThread: true,
                post: _ => true,
                () => {
                    StartWithSynchronousFailure(PhoneNumberA);
                    throw new InvalidOperationException("not reached");
                }
            );
        });
    }

    [Fact]
    public async Task start_off_callback_thread_is_posted_and_ends_like_the_verification()
    {
        var posted = new List<Action>();
        Verification? callbacks = null;
        var task = PostVerify(PhoneNumberA, posted, x => callbacks = x);
        Assert.Empty(_nativeCalls);
        Assert.False(task.IsCompleted);

        Assert.Single(posted)();
        Assert.Single(_nativeCalls);
        callbacks!.OnCodeSent("vid-a", "token-a");

        Assert.Equal("token-a", await task.WaitAsync(OverlapTimeout, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task synchronous_native_failure_of_posted_start_faults_task()
    {
        var posted = new List<Action>();
        var task = CallbackThreadStart.Run<string?>(
            isOnCallbackThread: false,
            post: x => {
                posted.Add(x);
                return true;
            },
            () => {
                StartWithSynchronousFailure(PhoneNumberA);
                throw new InvalidOperationException("not reached");
            }
        );

        Assert.Single(posted)();

        await Assert.ThrowsAsync<ArgumentException>(() => task.WaitAsync(OverlapTimeout, TestContext.Current.CancellationToken));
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

    private static void End(Verification callbacks, string end)
    {
        switch(end) {
            case "completed":
                callbacks.OnVerificationCompleted("auto-retrieved");
                break;
            case "failed":
                callbacks.OnVerificationFailed(new InvalidOperationException("late failure"));
                break;
            default:
                callbacks.OnCodeAutoRetrievalTimeOut("vid-a1");
                break;
        }
    }

    private (Task<string?> Task, Verification Callbacks) Resend(string phoneNumber)
    {
        return Verify(phoneNumber, forceResend: true);
    }

    // Callbacks: what the native callbacks of this call report to
    private (Task<string?> Task, Verification Callbacks) Verify(string phoneNumber, bool forceResend = false)
    {
        Verification? callbacks = null;
        var task = _sut.Start(phoneNumber, forceResend, x => {
            callbacks = x;
            _nativeCalls.Add(forceResend);
        });
        return (task, callbacks!);
    }

    // like PhoneNumberAuth for a call from another thread: the call gets its order before it is posted
    private Task<string?> PostVerify(string phoneNumber, List<Action> posted, Action<Verification> onStarted)
    {
        var callOrder = _sut.NextCallOrder();
        return CallbackThreadStart.Run(
            isOnCallbackThread: false,
            post: x => {
                posted.Add(x);
                return true;
            },
            () => _sut.Start(phoneNumber, forceResend: false, x => {
                onStarted(x);
                _nativeCalls.Add(false);
            }, callOrder)
        );
    }

    private void StartWithSynchronousFailure(string phoneNumber)
    {
        _ = _sut.Start(
            phoneNumber,
            forceResend: false,
            _ => throw new ArgumentException("native verification failed to start"));
    }

    private string GetCredential(string verificationCode)
    {
        return _sut.GetCredential(verificationCode, (id, code) => $"{id}:{code}");
    }

    private static string? AssertResult(Task<string?> task)
    {
        // checked synchronously so a regression fails the test instead of hanging it
        Assert.True(task.IsCompletedSuccessfully, $"Expected a completed task, but it is {task.Status}.");
        return task.Result;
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