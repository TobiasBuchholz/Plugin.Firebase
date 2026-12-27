namespace Plugin.Firebase.Auth.Internal;

/// <summary>
/// Gives phone number verification calls a task, for a native SDK that reports through callbacks, as Android's
/// <c>PhoneAuthProvider.OnVerificationStateChangedCallbacks</c> does.
/// </summary>
/// <remarks>
/// <para>
/// There is one task per native verification, not per call. Every call reaches the native SDK, which decides what a
/// repeat call for a number does: without a resend token it joins the verification it already has for the number and
/// reports nothing to the new callbacks, unless the earlier ones were dropped. The tracker mirrors that: a call without
/// a resend token gets the task of the number's current verification, pending or completed.
/// </para>
/// <para>
/// A verification stays current until the native SDK reports its end to any callbacks for the number: completed,
/// failed or auto-retrieval timed out. The next call then starts a new verification with a new task. The tracker
/// doesn't guess when the native SDK gives up a verification whose end it never reported.
/// </para>
/// </remarks>
/// <typeparam name="TCredential">The native phone auth credential type.</typeparam>
/// <typeparam name="TResendToken">The native token that forces a new verification for a phone number.</typeparam>
internal sealed class PhoneNumberVerificationTracker<TCredential, TResendToken>
    where TCredential : class
    where TResendToken : class
{
    /// <summary>
    /// How long a verification waits for the native SDK to report a sent code, a completed verification or a failure.
    /// The wait includes any reCAPTCHA challenge the native SDK shows before it sends the code.
    /// </summary>
    public static readonly TimeSpan DefaultTimeout = TimeSpan.FromMinutes(5);

    private readonly object _gate = new();
    private readonly TimeProvider _timeProvider;
    private readonly TimeSpan _timeout;
    private readonly Dictionary<string, Number> _numbers = new(StringComparer.Ordinal);
    private long _lastCallOrder;
    private long _latestCallOrder;
    private long _lastVerificationOrder;
    private Number? _latestNumber;
    private string? _lastVerificationId;

    public PhoneNumberVerificationTracker()
        : this(TimeProvider.System, DefaultTimeout)
    {
    }

    public PhoneNumberVerificationTracker(TimeProvider timeProvider, TimeSpan timeout)
    {
        _timeProvider = timeProvider;
        _timeout = timeout;
    }

    /// <summary>
    /// Returns the order of a call made now. Take it before handing the call to another thread and pass it to
    /// <see cref="Start"/>, so sign-in uses the number of the call that was made last, not of the one that started last.
    /// </summary>
    public long NextCallOrder()
    {
        return Interlocked.Increment(ref _lastCallOrder);
    }

    /// <summary>
    /// Runs <paramref name="startNativeVerification"/> for <paramref name="phoneNumber"/> and returns the task of the
    /// verification its callbacks report to: the number's current one, or a new one if there is none or
    /// <paramref name="forceResend"/> is set, because the native SDK starts a new verification for every call with a
    /// resend token. The task's result is the resend token the native SDK delivered with the sent code, if any.
    /// </summary>
    /// <remarks>
    /// Call this method on the thread that delivers the native callbacks (the main thread on Android, see
    /// <see cref="CallbackThreadStart"/>): <paramref name="startNativeVerification"/> runs under the tracker's lock, and
    /// the callbacks take it too. If it throws, nothing changes.
    /// </remarks>
    public Task<TResendToken?> Start(
        string phoneNumber,
        bool forceResend,
        Action<Verification> startNativeVerification,
        long? callOrder = null)
    {
        lock(_gate) {
            var order = callOrder ?? NextCallOrder();
            if(!_numbers.TryGetValue(phoneNumber, out var number)) {
                number = new Number();
            }
            var previous = number.Current;
            // The native SDK may still run a verification whose task timed out here. It joins the next call to that one,
            // so the new task takes over its callbacks.
            var timedOut = !forceResend && previous is { IsTimedOut: true } ? previous : null;
            var verification = forceResend || previous is null || timedOut is not null
                ? new Verification(this, number, ++_lastVerificationOrder, timedOut)
                : previous;
            var previousCredential = number.InstantCredential;
            // set before the native call, so a callback delivered during it finds the verification
            number.Current = verification;
            if(!ReferenceEquals(verification, previous)) {
                // a credential of an earlier verification isn't used once the number is verified again
                number.InstantCredential = null;
            }
            try {
                startNativeVerification(verification);
            } catch {
                timedOut?.TakeBackCallbacks();
                number.Current = previous;
                number.InstantCredential = previousCredential;
                throw;
            }
            _numbers[phoneNumber] = number;
            if(order > _latestCallOrder) {
                _latestCallOrder = order;
                _latestNumber = number;
            }
            verification.RestartTimeout();
            return verification.Task;
        }
    }

    /// <summary>
    /// Returns the credential for the number of the latest call: its instant credential if it was verified without a
    /// code, otherwise one created from <paramref name="verificationCode"/> and the verification ID of the last code
    /// sent to that number. If no code was sent to that number, the last code sent to any number is used.
    /// </summary>
    public TCredential GetCredential(
        string verificationCode,
        Func<string, string, TCredential> createCredential)
    {
        string verificationId;
        lock(_gate) {
            if(_latestNumber is null) {
                throw new InvalidOperationException(
                    "VerifyPhoneNumberAsync must be called before GetCredentialAsync."
                );
            }
            if(_latestNumber.InstantCredential is { } instantCredential) {
                return instantCredential;
            }
            verificationId = _latestNumber.VerificationId
                ?? _lastVerificationId
                ?? throw new InvalidOperationException(
                    "Phone number verification hasn't produced a verification ID. Await VerifyPhoneNumberAsync before signing in or linking."
                );
        }
        return createCredential(verificationId, verificationCode);
    }

    /// <summary>
    /// Call this when a phone credential is passed to the native SDK for sign-in or link. The native SDK then forgets
    /// its verifications for all numbers, whether or not the credential is accepted, so the next call for any number
    /// reaches the native SDK's own callbacks: it reports the code of an SMS it is still waiting for right away, and
    /// otherwise starts a new verification. Verifications that are still pending keep their callbacks and tasks.
    /// </summary>
    public void OnCredentialUsed()
    {
        lock(_gate) {
            foreach(var number in _numbers.Values) {
                number.Current = null;
            }
        }
    }

    /// <summary>
    /// What the tracker knows about one phone number.
    /// </summary>
    internal sealed class Number
    {
        /// <summary>
        /// The verification a call without a resend token joins, or null if the next call starts a new one.
        /// </summary>
        public Verification? Current { get; set; }

        public string? VerificationId { get; set; }

        /// <summary>
        /// The order of the verification that supplied <see cref="VerificationId"/>.
        /// </summary>
        public long VerificationIdOrder { get; set; }

        public TCredential? InstantCredential { get; set; }
    }

    /// <summary>
    /// One native verification as far as the tracker can tell, and the target of the native callbacks of every call
    /// that started or joined it.
    /// </summary>
    internal sealed class Verification
    {
        private readonly PhoneNumberVerificationTracker<TCredential, TResendToken> _owner;
        private readonly Number _number;
        private readonly long _order;
        // the number's verification ID when this verification started
        private readonly string? _earlierVerificationId;
        private readonly TaskCompletionSource<TResendToken?> _completion =
            new(TaskCreationOptions.RunContinuationsAsynchronously);
        private ITimer? _timeoutTimer;
        private int _nativeCalls;
        private bool _codeSent;
        private bool _ended;
        private TResendToken? _resendToken;
        // the verification that took over this one's callbacks after its task timed out
        private Verification? _successor;

        internal Verification(
            PhoneNumberVerificationTracker<TCredential, TResendToken> owner,
            Number number,
            long order,
            Verification? timedOut = null)
        {
            _owner = owner;
            _number = number;
            _order = order;
            _earlierVerificationId = number.VerificationId;
            if(timedOut is not null) {
                timedOut._successor = this;
                if(timedOut._codeSent) {
                    // the code arrived after the timeout
                    _codeSent = true;
                    _completion.TrySetResult(timedOut._resendToken);
                }
            }
        }

        public Task<TResendToken?> Task => _completion.Task;

        internal bool IsTimedOut { get; private set; }

        private bool IsPending => !_completion.Task.IsCompleted;

        internal void TakeBackCallbacks() => _successor = null;

        public void OnCodeSent(string verificationId, TResendToken resendToken)
        {
            lock(_owner._gate) {
                if(_successor is { } successor) {
                    successor.OnCodeSent(verificationId, resendToken);
                    return;
                }
                _codeSent = true;
                _resendToken = resendToken;
                RememberVerificationId(verificationId);
                Complete(x => x.TrySetResult(resendToken));
            }
        }

        public void OnVerificationCompleted(TCredential credential)
        {
            lock(_owner._gate) {
                if(_successor is { } successor) {
                    successor.OnVerificationCompleted(credential);
                    return;
                }
                if(!End()) {
                    return;
                }
                // Once a code was sent, the code is used even if the SMS was auto-retrieved. A late callback of an earlier
                // verification doesn't replace a newer code either.
                if(!_codeSent && _order >= _number.VerificationIdOrder) {
                    _number.InstantCredential = credential;
                }
                Complete(x => x.TrySetResult(null));
            }
        }

        public void OnVerificationFailed(Exception exception)
        {
            lock(_owner._gate) {
                if(_successor is { } successor) {
                    successor.OnVerificationFailed(exception);
                } else if(End()) {
                    Complete(x => x.TrySetException(exception));
                }
            }
        }

        public void OnCodeAutoRetrievalTimeOut(string verificationId)
        {
            lock(_owner._gate) {
                if(_successor is { } successor) {
                    successor.OnCodeAutoRetrievalTimeOut(verificationId);
                    return;
                }
                if(!_codeSent && verificationId == _earlierVerificationId) {
                    // The timeout of the number's earlier verification. The native SDK reports it here if it joined a
                    // call to that verification because this one, a resend, hadn't reached it yet.
                    return;
                }
                if(!End()) {
                    return;
                }
                if(!_codeSent) {
                    // the callbacks that got the sent code were dropped, and this is the first report with its ID
                    _codeSent = true;
                    RememberVerificationId(verificationId);
                }
                Complete(x => x.TrySetResult(null));
            }
        }

        internal void RestartTimeout()
        {
            if(IsPending) {
                // disposing the previous timer doesn't stop a callback that is already running
                var nativeCall = ++_nativeCalls;
                var timer = _owner._timeProvider.CreateTimer(
                    _ => OnTimeout(nativeCall),
                    null,
                    _owner._timeout,
                    Timeout.InfiniteTimeSpan
                );
                Interlocked.Exchange(ref _timeoutTimer, timer)?.Dispose();
            }
        }

        /// <summary>
        /// Records that the native SDK reported the end of a verification for the number, after which it starts a new one
        /// for the next call. A pending verification that another one's end is reported for stays joinable.
        /// </summary>
        private bool End()
        {
            if(_ended) {
                return false;
            }
            _ended = true;
            if(_number.Current is { } current && (ReferenceEquals(current, this) || !current.IsPending)) {
                _number.Current = null;
            }
            return true;
        }

        private void RememberVerificationId(string verificationId)
        {
            // an earlier verification's late code must not replace the ID of a later one for this number
            if(_order >= _number.VerificationIdOrder) {
                _number.VerificationId = verificationId;
                _number.VerificationIdOrder = _order;
                _number.InstantCredential = null;
                _owner._lastVerificationId = verificationId;
            }
        }

        private void Complete(Action<TaskCompletionSource<TResendToken?>> complete)
        {
            Interlocked.Exchange(ref _timeoutTimer, null)?.Dispose();
            complete(_completion);
        }

        private void OnTimeout(int nativeCall)
        {
            // no clock comparison: the timer firing is the deadline
            var exception = new TimeoutException(
                $"Phone number verification reported no sent code, completion or failure within {_owner._timeout.TotalSeconds:0} seconds. The native SDK may have dropped its callbacks, for example because the app went to the background before the code was sent. Call VerifyPhoneNumberAsync again."
            );
            lock(_owner._gate) {
                // under the lock, so a repeat call can't restart the timeout between the check and the completion
                if(nativeCall != _nativeCalls || !IsPending) {
                    return;
                }
                Complete(x => x.TrySetException(exception));
                // the next call gets a new task, which this verification's late callbacks complete
                IsTimedOut = true;
            }
        }
    }
}