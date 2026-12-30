using System.Diagnostics;
using Microsoft.Extensions.Time.Testing;
using Plugin.Firebase.Auth.Internal;
using Tracker = Plugin.Firebase.Auth.Internal.PhoneNumberVerificationTracker<string, string, Plugin.Firebase.UnitTests.Auth.FakeNativeCallbacks>;
using Verification = Plugin.Firebase.Auth.Internal.PhoneNumberVerificationTracker<string, string, Plugin.Firebase.UnitTests.Auth.FakeNativeCallbacks>.Verification;

namespace Plugin.Firebase.UnitTests.Auth;

/// <summary>
/// Stands in for the native callbacks object, which reports to the verification it was created for.
/// </summary>
internal sealed record FakeNativeCallbacks(Verification Verification);

public class PhoneNumberVerificationTrackerTests
{
    private const string PhoneNumberA = "+15555550100";
    private const string PhoneNumberB = "+15555550101";
    private static readonly TimeSpan VerificationTimeout = TimeSpan.FromSeconds(60);
    private static readonly TimeSpan OverlapTimeout = TimeSpan.FromSeconds(10);

    private readonly FakeTimeProvider _time = new();
    // one entry per native call: whether it passes a resend token
    private readonly List<bool> _nativeCalls = new();
    private readonly List<FakeNativeCallbacks> _passedCallbacks = new();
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
    public void timeout_callback_while_pending_faults_with_timeout()
    {
        // native missed the answer, for example because the activity had stopped
        var (task, callbacks) = Verify(PhoneNumberA);

        callbacks.OnTimeout();

        AssertFaultedWith<TimeoutException>(task);
        Assert.Throws<InvalidOperationException>(() => GetCredential("123456"));
        var (next, _) = Verify(PhoneNumberA);
        Assert.False(next.IsCompleted);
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
    public void repeat_call_while_pending_passes_same_callbacks_and_shares_task()
    {
        var (first, callbacks) = Verify(PhoneNumberA);

        var (second, repeated) = Verify(PhoneNumberA);

        Assert.Equal(new[] { false, false }, _nativeCalls);
        Assert.Same(_passedCallbacks[0], _passedCallbacks[1]);
        Assert.Same(callbacks, repeated);
        Assert.Same(first, second);
        Assert.False(first.IsCompleted);
    }

    [Fact]
    public void repeat_call_after_code_sent_passes_same_callbacks_and_returns_completed_task()
    {
        var (first, callbacks) = Verify(PhoneNumberA);
        callbacks.OnCodeSent("vid-a", "token-a");

        var (second, _) = Verify(PhoneNumberA);

        Assert.Equal(new[] { false, false }, _nativeCalls);
        Assert.Same(_passedCallbacks[0], _passedCallbacks[1]);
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

    [Fact]
    public void second_code_sent_and_timeout_callback_for_same_verification_are_accepted()
    {
        // native reports both again to a repeat call after a phone credential was used
        var (first, callbacks) = Verify(PhoneNumberA);
        callbacks.OnCodeSent("vid-a1", "token-a1");
        var (repeat, _) = Verify(PhoneNumberA);

        callbacks.OnCodeSent("vid-a1", "token-a1");

        Assert.Same(first, repeat);
        Assert.Same(first, Verify(PhoneNumberA).Task);
        callbacks.OnTimeout();
        var (next, _) = Verify(PhoneNumberA);
        callbacks.OnTimeout();
        Assert.Equal("token-a1", AssertResult(first));
        Assert.False(next.IsCompleted);
        Assert.Same(next, Verify(PhoneNumberA).Task);
        Assert.Equal("vid-a1:123456", GetCredential("123456"));
    }

    [Fact]
    public void second_code_sent_with_new_id_is_used()
    {
        // native reports two IDs to a resend that replaced a pending call
        var (task, callbacks) = Verify(PhoneNumberA);
        callbacks.OnCodeSent("vid-a1", "token-a1");

        callbacks.OnCodeSent("vid-a2", "token-a2");

        Assert.Equal("token-a1", AssertResult(task));
        Assert.Equal("vid-a2:654321", GetCredential("654321"));
    }

    [Fact]
    public void duplicate_end_callbacks_are_ignored()
    {
        var (_, first) = Verify(PhoneNumberA);
        first.OnCodeSent("vid-a1", "token-a1");
        first.OnTimeout();
        var (task, _) = Verify(PhoneNumberA);

        first.OnTimeout();
        first.OnVerificationFailed(new InvalidOperationException("late failure"));

        // the new verification is still the one the next call joins
        var (again, _) = Verify(PhoneNumberA);
        Assert.Same(task, again);
        Assert.False(task.IsCompleted);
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

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void resend_cancels_pending_task_of_replaced_verification(bool replacedIsResend)
    {
        var (replaced, _) = Verify(PhoneNumberA, forceResend: replacedIsResend);

        var (task, resend) = Resend(PhoneNumberA);

        Assert.True(replaced.IsCanceled);
        Assert.False(task.IsCompleted);
        Assert.NotSame(_passedCallbacks[0], _passedCallbacks[1]);
        // the replaced verification's deadline doesn't end the resend
        _time.Advance(VerificationTimeout - TimeSpan.FromTicks(1));
        resend.OnCodeSent("vid-a", "token-a");
        Assert.Equal("token-a", AssertResult(task));
    }

    [Fact]
    public void resend_does_not_cancel_pending_task_of_other_number()
    {
        var (other, _) = Verify(PhoneNumberB);

        Resend(PhoneNumberA);

        Assert.False(other.IsCompleted);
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

    [Fact]
    public void deadline_of_earlier_verification_does_not_end_the_resend()
    {
        var (_, first) = Verify(PhoneNumberA);
        first.OnCodeSent("vid-a1", "token-a1");
        _time.Advance(VerificationTimeout / 2);
        var (task, _) = Resend(PhoneNumberA);

        _time.Advance(VerificationTimeout / 2);

        Assert.False(task.IsCompleted);
        Assert.Same(task, Verify(PhoneNumberA).Task);
    }

    [Fact]
    public void timeout_callback_of_pending_resend_faults_it_and_keeps_previous_code()
    {
        var (_, first) = Verify(PhoneNumberA);
        first.OnCodeSent("vid-a1", "token-a1");
        var (task, resend) = Resend(PhoneNumberA);

        resend.OnTimeout();

        AssertFaultedWith<TimeoutException>(task);
        Assert.Equal("vid-a1:654321", GetCredential("654321"));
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

        callbacksA.OnTimeout();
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
        _ = _sut.Start(PhoneNumberA, forceResend: false, x => new FakeNativeCallbacks(x), x => callbacksA = x.Verification, earlier);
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

        AssertFaultedWith<TimeoutException>(task);
        Assert.Throws<InvalidOperationException>(() => GetCredential("123456"));
    }

    [Fact]
    public void deadline_ends_verification_after_code_sent_without_timeout_callback()
    {
        // the activity stopped after the code was sent, so native never reports the timeout
        var (first, callbacks) = Verify(PhoneNumberA);
        callbacks.OnCodeSent("vid-a", "token-a");
        _time.Advance(VerificationTimeout - TimeSpan.FromTicks(1));
        Assert.Same(first, Verify(PhoneNumberA).Task);
        _time.Advance(TimeSpan.FromTicks(1));

        var (next, _) = Verify(PhoneNumberA);

        Assert.Equal("token-a", AssertResult(first));
        Assert.False(next.IsCompleted);
        Assert.NotSame(_passedCallbacks[0], _passedCallbacks[^1]);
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

    [Theory]
    [InlineData("code sent")]
    [InlineData("completed")]
    [InlineData("failed")]
    [InlineData("timed out")]
    public void late_callbacks_of_timed_out_verification_do_not_affect_next_call(string callback)
    {
        var (_, first) = Verify(PhoneNumberA);
        _time.Advance(VerificationTimeout);
        var (task, _) = Verify(PhoneNumberA);

        if(callback == "code sent") {
            first.OnCodeSent("vid-stale", "token-stale");
        } else {
            End(first, callback);
        }

        Assert.False(task.IsCompleted);
        Assert.Same(task, Verify(PhoneNumberA).Task);
        Assert.Throws<InvalidOperationException>(() => GetCredential("123456"));
    }

    [Fact]
    public void resend_after_timeout_does_not_take_over_late_callbacks()
    {
        var (_, old) = Verify(PhoneNumberA);
        old.OnCodeSent("vid-a1", "token-a1");
        old.OnTimeout();
        var (_, timedOut) = Verify(PhoneNumberA);
        _time.Advance(VerificationTimeout);
        var (task, _) = Resend(PhoneNumberA);

        timedOut.OnVerificationFailed(new InvalidOperationException("late failure"));

        Assert.False(task.IsCompleted);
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
    public void repeat_call_while_pending_does_not_restart_timeout()
    {
        var (task, _) = Verify(PhoneNumberA);
        _time.Advance(VerificationTimeout - TimeSpan.FromSeconds(1));

        Verify(PhoneNumberA);
        _time.Advance(TimeSpan.FromSeconds(1));

        AssertFaultedWith<TimeoutException>(task);
    }

    [Fact]
    public void failure_reported_during_native_call_ends_verification()
    {
        var task = _sut.Start(
            PhoneNumberA,
            forceResend: false,
            x => new FakeNativeCallbacks(x),
            x => x.Verification.OnVerificationFailed(new InvalidOperationException("invalid phone number")));

        AssertFaultedWith<InvalidOperationException>(task);
        Assert.False(Verify(PhoneNumberA).Task.IsCompleted);
    }

    [Fact]
    public void timeout_fires_even_if_wall_clock_has_not_reached_due_time()
    {
        // real timers run on the tick count and can fire before GetUtcNow reaches the due time
        var sut = new Tracker(new FrozenWallClock(_time), VerificationTimeout);
        var task = sut.Start(PhoneNumberA, forceResend: false, x => new FakeNativeCallbacks(x), _ => { });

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
            tasks.Add(new Tracker(TimeProvider.System, timeout).Start(PhoneNumberA, forceResend: false, x => new FakeNativeCallbacks(x), _ => { }));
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
            _ = _sut.Start(
                PhoneNumberA,
                forceResend: true,
                x => new FakeNativeCallbacks(x),
                _ => throw new ArgumentException("failed to start"));
        });
        Assert.False(current.IsCompleted);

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
        void StartNative(FakeNativeCallbacks x)
        {
            startedOnCallbackThread.Add(main.IsCurrent);
            // only a start that wasn't handed to the callback thread gets here while the callback is being delivered
            callUnderWay.Set();
            lock(nativeCallbackList) {
                callbacks = x.Verification;
            }
        }
        var first = await main.Invoke(() => _sut.Start(PhoneNumberA, forceResend: false, x => new FakeNativeCallbacks(x), StartNative));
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
                () => _sut.Start(PhoneNumberA, forceResend: false, x => new FakeNativeCallbacks(x), StartNative)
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
                callbacks.OnTimeout();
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
        var task = _sut.Start(phoneNumber, forceResend, x => new FakeNativeCallbacks(x), x => {
            callbacks = x.Verification;
            _passedCallbacks.Add(x);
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
            () => _sut.Start(phoneNumber, forceResend: false, x => new FakeNativeCallbacks(x), x => {
                onStarted(x.Verification);
                _nativeCalls.Add(false);
            }, callOrder)
        );
    }

    private void StartWithSynchronousFailure(string phoneNumber)
    {
        _ = _sut.Start(
            phoneNumber,
            forceResend: false,
            x => new FakeNativeCallbacks(x),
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