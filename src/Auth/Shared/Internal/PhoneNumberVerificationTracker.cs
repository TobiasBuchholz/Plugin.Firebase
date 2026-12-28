namespace Plugin.Firebase.Auth.Internal;

/// <summary>
/// Gives phone number verification calls a task, for a native SDK that reports through callbacks, as Android's
/// <c>PhoneAuthProvider.OnVerificationStateChangedCallbacks</c> does.
/// </summary>
/// <remarks>
/// <para>
/// There is one task and one callbacks object per native verification, not per call. Every call reaches the native SDK,
/// which decides what it does. A call without a resend token passes the callbacks of the number's current verification
/// and gets its task, pending or completed.
/// </para>
/// <para>
/// A verification ends when the native SDK reports that it completed, failed or timed out, or when the timeout passed
/// to the native SDK has elapsed since the call that started it, because the native SDK often reports nothing at all.
/// The next call then starts a new verification.
/// </para>
/// <para>
/// The verification IDs and credentials are kept only for the sign-in and link methods that take just a code.
/// </para>
/// </remarks>
/// <typeparam name="TCredential">The native phone auth credential type.</typeparam>
/// <typeparam name="TResendToken">The native token that forces a new verification for a phone number.</typeparam>
/// <typeparam name="TCallbacks">The native callbacks type.</typeparam>
internal sealed class PhoneNumberVerificationTracker<TCredential, TResendToken, TCallbacks>
    where TCredential : class
    where TResendToken : class
    where TCallbacks : class
{
    private readonly object _gate = new();
    private readonly TimeProvider _timeProvider;
    private readonly TimeSpan _timeout;
    private readonly Dictionary<string, Number> _numbers = new(StringComparer.Ordinal);
    private long _lastCallOrder;
    private long _latestCallOrder;
    private Number? _latestNumber;
    private string? _lastVerificationId;

    /// <param name="timeProvider">Supplies the timers.</param>
    /// <param name="timeout">The timeout that is passed to the native SDK.</param>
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
    /// Runs <paramref name="startNativeVerification"/> for <paramref name="phoneNumber"/> with the callbacks of the
    /// number's current verification and returns its task. If there is no current one, or
    /// <paramref name="forceResend"/> is set, it starts a new verification with callbacks from
    /// <paramref name="createCallbacks"/>. A pending task of the verification that a resend replaces is canceled,
    /// because the native SDK reports nothing further to its callbacks. The task's result is the resend token the native
    /// SDK delivered with the sent code, if any.
    /// </summary>
    /// <remarks>
    /// Call this method on the thread that delivers the native callbacks (the main thread on Android, see
    /// <see cref="CallbackThreadStart"/>): <paramref name="startNativeVerification"/> runs under the tracker's lock, and
    /// the callbacks take it too. If it throws, nothing changes.
    /// </remarks>
    public Task<TResendToken?> Start(
        string phoneNumber,
        bool forceResend,
        Func<Verification, TCallbacks> createCallbacks,
        Action<TCallbacks> startNativeVerification,
        long? callOrder = null)
    {
        lock(_gate) {
            var order = callOrder ?? NextCallOrder();
            if(!_numbers.TryGetValue(phoneNumber, out var number)) {
                number = new Number();
            }
            if(!forceResend && number.Verification is { HasEnded: false } current) {
                startNativeVerification(current.Callbacks);
                UseForSignIn(number, order);
                return current.Task;
            }

            var previous = number.Verification;
            var previousCredential = number.InstantCredential;
            var verification = new Verification(this, number, createCallbacks);
            // set before the native call, so a callback delivered during it finds the verification
            number.Verification = verification;
            // a credential of an earlier verification isn't used once the number is verified again
            number.InstantCredential = null;
            try {
                startNativeVerification(verification.Callbacks);
            } catch {
                number.Verification = previous;
                number.InstantCredential = previousCredential;
                throw;
            }
            previous?.Replace();
            verification.StartTimeout();
            _numbers[phoneNumber] = number;
            UseForSignIn(number, order);
            return verification.Task;
        }
    }

    private void UseForSignIn(Number number, long callOrder)
    {
        if(callOrder > _latestCallOrder) {
            _latestCallOrder = callOrder;
            _latestNumber = number;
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
    /// What the tracker knows about one phone number.
    /// </summary>
    internal sealed class Number
    {
        /// <summary>
        /// The number's latest verification. A call without a resend token joins it unless it has ended.
        /// </summary>
        public Verification? Verification { get; set; }

        public string? VerificationId { get; set; }

        public TCredential? InstantCredential { get; set; }
    }

    /// <summary>
    /// One native verification, and the target of its native callbacks. The native SDK can report a sent code and a
    /// timeout more than once for the same verification.
    /// </summary>
    internal sealed class Verification
    {
        private readonly PhoneNumberVerificationTracker<TCredential, TResendToken, TCallbacks> _owner;
        private readonly Number _number;
        private readonly TaskCompletionSource<TResendToken?> _completion =
            new(TaskCreationOptions.RunContinuationsAsynchronously);
        private ITimer? _timeoutTimer;
        private bool _codeSent;

        internal Verification(
            PhoneNumberVerificationTracker<TCredential, TResendToken, TCallbacks> owner,
            Number number,
            Func<Verification, TCallbacks> createCallbacks)
        {
            _owner = owner;
            _number = number;
            Callbacks = createCallbacks(this);
        }

        internal TCallbacks Callbacks { get; }

        internal Task<TResendToken?> Task => _completion.Task;

        internal bool HasEnded { get; private set; }

        private bool IsLatest => ReferenceEquals(_number.Verification, this);

        public void OnCodeSent(string verificationId, TResendToken resendToken)
        {
            lock(_owner._gate) {
                _codeSent = true;
                if(IsLatest) {
                    _number.VerificationId = verificationId;
                    _number.InstantCredential = null;
                    _owner._lastVerificationId = verificationId;
                }
                _completion.TrySetResult(resendToken);
            }
        }

        public void OnVerificationCompleted(TCredential credential)
        {
            lock(_owner._gate) {
                // once a code was sent, the code is used even if the SMS was auto-retrieved
                if(!_codeSent && IsLatest) {
                    _number.InstantCredential = credential;
                }
                _completion.TrySetResult(null);
                End();
            }
        }

        public void OnVerificationFailed(Exception exception)
        {
            lock(_owner._gate) {
                _completion.TrySetException(exception);
                End();
            }
        }

        /// <summary>
        /// Call this when the native SDK reports the timeout. The timer calls it too, because the native SDK doesn't
        /// always report it.
        /// </summary>
        public void OnTimeout()
        {
            lock(_owner._gate) {
                _completion.TrySetException(new TimeoutException(
                    "The native SDK reported no sent code, completion or failure before the phone number verification timed out."
                ));
                End();
            }
        }

        /// <summary>
        /// Ends this verification because a resend started a new one for the number.
        /// </summary>
        internal void Replace()
        {
            _completion.TrySetCanceled();
            End();
        }

        internal void StartTimeout()
        {
            _timeoutTimer = _owner._timeProvider.CreateTimer(
                _ => OnTimeout(),
                null,
                _owner._timeout,
                Timeout.InfiniteTimeSpan
            );
        }

        private void End()
        {
            HasEnded = true;
            _timeoutTimer?.Dispose();
        }
    }
}