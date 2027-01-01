#pragma warning disable CA1416 // reads the Android-only members of the result

using System.Diagnostics;
using Microsoft.Extensions.Time.Testing;
using Plugin.Firebase.Auth;
using Plugin.Firebase.Auth.Internal;
using Tracker = Plugin.Firebase.Auth.Internal.PhoneNumberVerificationTracker<Plugin.Firebase.UnitTests.Auth.FakeNativeCallbacks>;
using Verification = Plugin.Firebase.Auth.Internal.PhoneNumberVerificationTracker<Plugin.Firebase.UnitTests.Auth.FakeNativeCallbacks>.Verification;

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
    private static readonly PhoneAuthResendToken TokenA = new("token-a");
    private static readonly PhoneAuthResendToken TokenB = new("token-b");
    private static readonly AuthCredential Credential = new("native", "phone");

    private readonly FakeTimeProvider _time = new();
    // one entry per native call: whether it passes a resend token
    private readonly List<bool> _nativeCalls = new();
    private readonly List<FakeNativeCallbacks> _passedCallbacks = new();
    private readonly Tracker _sut;

    public PhoneNumberVerificationTrackerTests()
    {
        _sut = new Tracker(_time);
    }

    [Fact]
    public void code_sent_completes_task_with_id_and_token_and_leaves_credential_pending()
    {
        var (task, callbacks) = Verify(PhoneNumberA);
        Assert.False(task.IsCompleted);

        callbacks.OnCodeSent("vid-a", TokenA);

        var result = AssertResult(task);
        Assert.Equal("vid-a", result.VerificationId);
        Assert.Same(TokenA, result.ResendToken);
        Assert.False(result.RetrievedCredential!.IsCompleted);
    }

    [Fact]
    public void verification_completed_without_code_completes_task_with_credential_only()
    {
        var (task, callbacks) = Verify(PhoneNumberA);

        callbacks.OnVerificationCompleted(Credential);

        var result = AssertResult(task);
        Assert.Null(result.VerificationId);
        Assert.Null(result.ResendToken);
        Assert.Same(Credential, AssertRetrieved(result));
    }

    [Fact]
    public void verification_failure_faults_task_with_reported_exception()
    {
        var failure = new InvalidOperationException("invalid phone number");
        var (task, callbacks) = Verify(PhoneNumberA);

        callbacks.OnVerificationFailed(failure);

        Assert.Same(failure, AssertFaultedWith<InvalidOperationException>(task));
    }

    [Fact]
    public void timeout_callback_while_pending_faults_with_timeout()
    {
        // native missed the answer, for example because the activity had stopped
        var (task, callbacks) = Verify(PhoneNumberA);

        callbacks.OnTimeout();

        AssertFaultedWith<TimeoutException>(task);
    }

    [Fact]
    public void credential_retrieved_after_code_sent_completes_credential_task()
    {
        var (task, callbacks) = Verify(PhoneNumberA);
        callbacks.OnCodeSent("vid-a", TokenA);

        callbacks.OnVerificationCompleted(Credential);

        var result = AssertResult(task);
        Assert.Equal("vid-a", result.VerificationId);
        Assert.Same(Credential, AssertRetrieved(result));
    }

    [Theory]
    [InlineData("failed")]
    [InlineData("timed out")]
    [InlineData("deadline")]
    [InlineData("resend")]
    public void end_without_retrieved_credential_completes_credential_task_with_null(string end)
    {
        var (task, callbacks) = Verify(PhoneNumberA);
        callbacks.OnCodeSent("vid-a", TokenA);

        switch(end) {
            case "deadline":
                _time.Advance(VerificationTimeout);
                break;
            case "resend":
                Resend(PhoneNumberA);
                break;
            default:
                End(callbacks, end);
                break;
        }

        var result = AssertResult(task);
        Assert.Equal("vid-a", result.VerificationId);
        Assert.Null(AssertRetrieved(result));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void repeat_call_passes_same_callbacks_and_returns_same_task(bool codeSent)
    {
        var (first, callbacks) = Verify(PhoneNumberA);
        if(codeSent) {
            callbacks.OnCodeSent("vid-a", TokenA);
        }

        var (second, _) = Verify(PhoneNumberA);

        Assert.Equal(new[] { false, false }, _nativeCalls);
        Assert.Same(_passedCallbacks[0], _passedCallbacks[1]);
        Assert.Same(first, second);
        Assert.Equal(codeSent, second.IsCompleted);
    }

    [Fact]
    public void repeat_call_does_not_restart_deadline()
    {
        var (task, _) = Verify(PhoneNumberA);
        _time.Advance(VerificationTimeout - TimeSpan.FromSeconds(1));

        Verify(PhoneNumberA);
        _time.Advance(TimeSpan.FromSeconds(1));

        AssertFaultedWith<TimeoutException>(task);
    }

    [Theory]
    [InlineData(10)]
    [InlineData(120)]
    public void repeat_call_with_different_timeout_joins_and_keeps_deadline(int timeoutSeconds)
    {
        var (first, _) = Verify(PhoneNumberA);

        var (second, _) = Verify(PhoneNumberA, timeout: TimeSpan.FromSeconds(timeoutSeconds));

        Assert.Same(first, second);
        Assert.Same(_passedCallbacks[0], _passedCallbacks[1]);
        _time.Advance(VerificationTimeout - TimeSpan.FromTicks(1));
        Assert.False(first.IsCompleted);
        _time.Advance(TimeSpan.FromTicks(1));
        AssertFaultedWith<TimeoutException>(first);
    }

    [Theory]
    [InlineData("completed")]
    [InlineData("failed")]
    [InlineData("timed out")]
    public void call_after_reported_end_starts_new_verification(string end)
    {
        var (first, callbacks) = Verify(PhoneNumberA);
        callbacks.OnCodeSent("vid-a1", TokenA);
        End(callbacks, end);

        var (second, next) = Verify(PhoneNumberA);

        Assert.NotSame(_passedCallbacks[0], _passedCallbacks[1]);
        Assert.False(second.IsCompleted);
        next.OnCodeSent("vid-a2", TokenB);
        Assert.Equal("vid-a1", AssertResult(first).VerificationId);
        Assert.Equal("vid-a2", AssertResult(second).VerificationId);
    }

    [Fact]
    public void second_code_sent_and_timeout_callback_for_same_verification_are_accepted()
    {
        // native reports both again to a repeat call after a phone credential was used
        var (first, callbacks) = Verify(PhoneNumberA);
        callbacks.OnCodeSent("vid-a", TokenA);
        Verify(PhoneNumberA);

        callbacks.OnCodeSent("vid-a", TokenA);

        Assert.Same(first, Verify(PhoneNumberA).Task);
        callbacks.OnTimeout();
        var (next, _) = Verify(PhoneNumberA);
        callbacks.OnTimeout();
        Assert.Equal("vid-a", AssertResult(first).VerificationId);
        Assert.False(next.IsCompleted);
        Assert.Same(next, Verify(PhoneNumberA).Task);
    }

    [Fact]
    public void second_code_sent_with_new_id_does_not_change_result()
    {
        // native reports two IDs to a resend that replaced a pending call
        var (task, callbacks) = Verify(PhoneNumberA);
        callbacks.OnCodeSent("vid-a1", TokenA);

        callbacks.OnCodeSent("vid-a2", TokenB);

        var result = AssertResult(task);
        Assert.Equal("vid-a1", result.VerificationId);
        Assert.Same(TokenA, result.ResendToken);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void resend_cancels_pending_task_of_replaced_verification(bool replacedIsResend)
    {
        var (replaced, _) = Verify(PhoneNumberA, forceResend: replacedIsResend);

        var (task, resend) = Resend(PhoneNumberA);

        Assert.True(replaced.IsCanceled);
        Assert.False(task.IsCompleted);
        Assert.NotSame(_passedCallbacks[0], _passedCallbacks[1]);
        Assert.Equal(new[] { replacedIsResend, true }, _nativeCalls);
        resend.OnCodeSent("vid-a", TokenA);
        Assert.Equal("vid-a", AssertResult(task).VerificationId);
    }

    [Fact]
    public void resend_keeps_completed_result_of_replaced_verification()
    {
        var (first, callbacks) = Verify(PhoneNumberA);
        callbacks.OnCodeSent("vid-a1", TokenA);

        var (task, resend) = Resend(PhoneNumberA);
        resend.OnCodeSent("vid-a2", TokenB);

        Assert.Equal("vid-a1", AssertResult(first).VerificationId);
        Assert.Equal("vid-a2", AssertResult(task).VerificationId);
    }

    [Fact]
    public void call_without_token_joins_pending_resend()
    {
        Verify(PhoneNumberA);
        var (resend, _) = Resend(PhoneNumberA);

        var (task, _) = Verify(PhoneNumberA);

        Assert.Same(resend, task);
        Assert.Same(_passedCallbacks[1], _passedCallbacks[2]);
    }

    [Fact]
    public void deadline_of_replaced_verification_does_not_end_resend()
    {
        Verify(PhoneNumberA);
        _time.Advance(VerificationTimeout / 2);
        var (task, _) = Resend(PhoneNumberA);

        _time.Advance(VerificationTimeout / 2);

        Assert.False(task.IsCompleted);
        Assert.Same(task, Verify(PhoneNumberA).Task);
        _time.Advance(VerificationTimeout / 2);
        AssertFaultedWith<TimeoutException>(task);
    }

    [Theory]
    [InlineData("code sent", false)]
    [InlineData("completed", false)]
    [InlineData("failed", false)]
    [InlineData("timed out", false)]
    [InlineData("code sent", true)]
    [InlineData("completed", true)]
    [InlineData("failed", true)]
    [InlineData("timed out", true)]
    public void late_callbacks_of_ended_verification_do_not_affect_current_one(string callback, bool replacedByResend)
    {
        var (_, ended) = Verify(PhoneNumberA);
        if(!replacedByResend) {
            _time.Advance(VerificationTimeout);
        }
        var (task, _) = Verify(PhoneNumberA, forceResend: replacedByResend);

        if(callback == "code sent") {
            ended.OnCodeSent("vid-stale", TokenB);
        } else {
            End(ended, callback);
        }

        Assert.False(task.IsCompleted);
        Assert.Same(task, Verify(PhoneNumberA).Task);
    }

    [Fact]
    public void verifications_of_different_numbers_do_not_affect_each_other()
    {
        var (taskA, callbacksA) = Verify(PhoneNumberA);

        var (taskB, _) = Verify(PhoneNumberB);
        Resend(PhoneNumberB);

        Assert.True(taskB.IsCanceled);
        Assert.False(taskA.IsCompleted);
        Assert.Same(taskA, Verify(PhoneNumberA).Task);
        callbacksA.OnCodeSent("vid-a", TokenA);
        Assert.Equal("vid-a", AssertResult(taskA).VerificationId);
        Assert.False(Verify(PhoneNumberB).Task.IsCompleted);
    }

    [Theory]
    [InlineData(1, 1)]
    [InlineData(60, 60)]
    [InlineData(120, 120)]
    // 0 turns off SMS retrieval natively
    [InlineData(0, 60)]
    public void pending_verification_faults_when_deadline_has_elapsed(int timeoutSeconds, int deadlineSeconds)
    {
        var (task, _) = Verify(PhoneNumberA, timeout: TimeSpan.FromSeconds(timeoutSeconds));

        _time.Advance(TimeSpan.FromSeconds(deadlineSeconds) - TimeSpan.FromTicks(1));
        Assert.False(task.IsCompleted);
        _time.Advance(TimeSpan.FromTicks(1));

        AssertFaultedWith<TimeoutException>(task);
        Assert.False(Verify(PhoneNumberA).Task.IsCompleted);
        Assert.NotSame(_passedCallbacks[0], _passedCallbacks[1]);
    }

    [Fact]
    public void deadline_ends_verification_after_code_sent_without_timeout_callback()
    {
        // the activity stopped after the code was sent, so native never reports the timeout
        var (first, callbacks) = Verify(PhoneNumberA);
        callbacks.OnCodeSent("vid-a", TokenA);
        _time.Advance(VerificationTimeout - TimeSpan.FromTicks(1));
        Assert.Same(first, Verify(PhoneNumberA).Task);
        _time.Advance(TimeSpan.FromTicks(1));

        var (next, _) = Verify(PhoneNumberA);

        Assert.Equal("vid-a", AssertResult(first).VerificationId);
        Assert.False(next.IsCompleted);
        Assert.NotSame(_passedCallbacks[0], _passedCallbacks[^1]);
    }

    [Fact]
    public void failure_reported_during_native_call_ends_verification()
    {
        var task = Start(
            _sut,
            x => x.Verification.OnVerificationFailed(new InvalidOperationException("invalid phone number")));

        AssertFaultedWith<InvalidOperationException>(task);
        Assert.False(Verify(PhoneNumberA).Task.IsCompleted);
    }

    [Fact]
    public void deadline_fires_even_if_wall_clock_has_not_reached_due_time()
    {
        // real timers run on the tick count and can fire before GetUtcNow reaches the due time
        var task = Start(new Tracker(new FrozenWallClock(_time)), _ => { });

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
            tasks.Add(new Tracker(TimeProvider.System).Start(PhoneNumberA, timeout, forceResend: false, x => new FakeNativeCallbacks(x), _ => { }));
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
    public void synchronous_native_failure_of_first_call_leaves_no_verification()
    {
        // the native call throws before it schedules any work
        Assert.Throws<ArgumentException>(() => StartWithSynchronousFailure());

        Assert.False(Verify(PhoneNumberA).Task.IsCompleted);
        Assert.Single(_nativeCalls);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void synchronous_native_failure_of_later_call_keeps_current_verification(bool forceResend)
    {
        var (task, callbacks) = Verify(PhoneNumberA);

        Assert.Throws<ArgumentException>(() => StartWithSynchronousFailure(forceResend));

        Assert.False(task.IsCompleted);
        Assert.Same(task, Verify(PhoneNumberA).Task);
        callbacks.OnCodeSent("vid-a", TokenA);
        Assert.Equal("vid-a", AssertResult(task).VerificationId);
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
        var first = await main.Invoke(() => Start(_sut, StartNative));
        callUnderWay.Reset();

        var dispatch = main.Run(() => {
            lock(nativeCallbackList) {
                dispatching.Set();
                Assert.True(callUnderWay.Wait(OverlapTimeout));
                callbacks!.OnCodeSent("vid-a", TokenA);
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
                () => Start(_sut, StartNative)
            );
        }, TestContext.Current.CancellationToken, TaskCreationOptions.DenyChildAttach, TaskScheduler.Default);

        // on a deadlock these time out instead of hanging the run
        var second = await backgroundStart.WaitAsync(OverlapTimeout, TestContext.Current.CancellationToken);
        await dispatch.WaitAsync(OverlapTimeout, TestContext.Current.CancellationToken);
        Assert.Equal("vid-a", (await first.WaitAsync(OverlapTimeout, TestContext.Current.CancellationToken)).VerificationId);
        Assert.Equal("vid-a", (await second.WaitAsync(OverlapTimeout, TestContext.Current.CancellationToken)).VerificationId);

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
            _ = CallbackThreadStart.Run<PhoneVerificationResult>(
                isOnCallbackThread: true,
                post: _ => true,
                () => {
                    StartWithSynchronousFailure();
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
        var task = PostVerify(posted, x => callbacks = x);
        Assert.Empty(_nativeCalls);
        Assert.False(task.IsCompleted);

        Assert.Single(posted)();
        Assert.Single(_nativeCalls);
        callbacks!.OnCodeSent("vid-a", TokenA);

        Assert.Equal("vid-a", (await task.WaitAsync(OverlapTimeout, TestContext.Current.CancellationToken)).VerificationId);
    }

    [Fact]
    public async Task synchronous_native_failure_of_posted_start_faults_task()
    {
        var posted = new List<Action>();
        var task = CallbackThreadStart.Run<PhoneVerificationResult>(
            isOnCallbackThread: false,
            post: x => {
                posted.Add(x);
                return true;
            },
            () => {
                StartWithSynchronousFailure();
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
                callbacks.OnVerificationCompleted(Credential);
                break;
            case "failed":
                callbacks.OnVerificationFailed(new InvalidOperationException("late failure"));
                break;
            case "timed out":
                callbacks.OnTimeout();
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(end), end, null);
        }
    }

    private (Task<PhoneVerificationResult> Task, Verification Callbacks) Resend(string phoneNumber)
    {
        return Verify(phoneNumber, forceResend: true);
    }

    // Callbacks: what the native callbacks of this call report to
    private (Task<PhoneVerificationResult> Task, Verification Callbacks) Verify(
        string phoneNumber,
        bool forceResend = false,
        TimeSpan? timeout = null)
    {
        Verification? callbacks = null;
        var task = _sut.Start(phoneNumber, timeout ?? VerificationTimeout, forceResend, x => new FakeNativeCallbacks(x), x => {
            callbacks = x.Verification;
            _passedCallbacks.Add(x);
            _nativeCalls.Add(forceResend);
        });
        return (task, callbacks!);
    }

    private static Task<PhoneVerificationResult> Start(
        Tracker sut,
        Action<FakeNativeCallbacks> startNativeVerification,
        bool forceResend = false)
    {
        return sut.Start(PhoneNumberA, VerificationTimeout, forceResend, x => new FakeNativeCallbacks(x), startNativeVerification);
    }

    // like PhoneNumberAuth for a call from another thread
    private Task<PhoneVerificationResult> PostVerify(List<Action> posted, Action<Verification> onStarted)
    {
        return CallbackThreadStart.Run(
            isOnCallbackThread: false,
            post: x => {
                posted.Add(x);
                return true;
            },
            () => Start(_sut, x => {
                onStarted(x.Verification);
                _nativeCalls.Add(false);
            })
        );
    }

    private void StartWithSynchronousFailure(bool forceResend = false)
    {
        _ = Start(_sut, _ => throw new ArgumentException("native verification failed to start"), forceResend);
    }

    private static PhoneVerificationResult AssertResult(Task<PhoneVerificationResult> task)
    {
        // checked synchronously so a regression fails the test instead of hanging it
        Assert.True(task.IsCompletedSuccessfully, $"Expected a completed task, but it is {task.Status}.");
        return task.Result;
    }

    private static AuthCredential? AssertRetrieved(PhoneVerificationResult result)
    {
        Assert.True(result.RetrievedCredential!.IsCompletedSuccessfully, "Expected a completed credential task.");
        return result.RetrievedCredential.Result;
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