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
/// </remarks>
/// <typeparam name="TCallbacks">The native callbacks type.</typeparam>
internal sealed class PhoneNumberVerificationTracker<TCallbacks>
    where TCallbacks : class
{
    // a native timeout of 0 only turns off SMS retrieval, so it can't be the deadline of the task
    private static readonly TimeSpan DeadlineWithoutTimeout = TimeSpan.FromSeconds(60);

    private readonly object _gate = new();
    private readonly TimeProvider _timeProvider;
    private readonly Dictionary<string, Verification> _currentVerifications = new(StringComparer.Ordinal);

    public PhoneNumberVerificationTracker(TimeProvider timeProvider)
    {
        _timeProvider = timeProvider;
    }

    /// <summary>
    /// Runs <paramref name="startNativeVerification"/> for <paramref name="phoneNumber"/> with the callbacks of the
    /// number's current verification and returns its task. If there is no current one, or
    /// <paramref name="forceResend"/> is set, it starts a new verification with callbacks from
    /// <paramref name="createCallbacks"/>. A pending task of the verification that a resend replaces is canceled,
    /// because the native SDK reports nothing further to its callbacks.
    /// </summary>
    /// <remarks>
    /// Call this method on the thread that delivers the native callbacks (the main thread on Android, see
    /// <see cref="CallbackThreadStart"/>): <paramref name="startNativeVerification"/> runs under the tracker's lock, and
    /// the callbacks take it too. If it throws, nothing changes.
    /// </remarks>
    /// <param name="phoneNumber">The phone number.</param>
    /// <param name="timeout">
    /// The timeout that is passed to the native SDK. It is the deadline of a verification this call starts, or 60
    /// seconds if it is 0. A call that joins the current verification doesn't change its deadline.
    /// </param>
    /// <param name="forceResend">Whether the native call passes a resend token.</param>
    /// <param name="createCallbacks">Creates the native callbacks that report to the given verification.</param>
    /// <param name="startNativeVerification">The native call.</param>
    public Task<PhoneVerificationResult> Start(
        string phoneNumber,
        TimeSpan timeout,
        bool forceResend,
        Func<Verification, TCallbacks> createCallbacks,
        Action<TCallbacks> startNativeVerification)
    {
        lock(_gate) {
            _currentVerifications.TryGetValue(phoneNumber, out var current);
            if(current is not null && !forceResend) {
                startNativeVerification(current.Callbacks);
                return current.Task;
            }

            var verification = new Verification(this, phoneNumber, createCallbacks);
            // set before the native call, so a callback delivered during it can end the verification
            _currentVerifications[phoneNumber] = verification;
            try {
                startNativeVerification(verification.Callbacks);
            } catch {
                if(current is null) {
                    _currentVerifications.Remove(phoneNumber);
                } else {
                    _currentVerifications[phoneNumber] = current;
                }
                throw;
            }
            current?.Replace();
            verification.StartDeadline(timeout == TimeSpan.Zero ? DeadlineWithoutTimeout : timeout);
            return verification.Task;
        }
    }

    /// <summary>
    /// One native verification, and the target of its native callbacks. The native SDK can report a sent code and a
    /// timeout more than once for the same verification.
    /// </summary>
    internal sealed class Verification
    {
        private readonly PhoneNumberVerificationTracker<TCallbacks> _owner;
        private readonly string _phoneNumber;
        private readonly TaskCompletionSource<PhoneVerificationResult> _result =
            new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly TaskCompletionSource<AuthCredential?> _retrievedCredential =
            new(TaskCreationOptions.RunContinuationsAsynchronously);
        private ITimer? _deadlineTimer;

        internal Verification(
            PhoneNumberVerificationTracker<TCallbacks> owner,
            string phoneNumber,
            Func<Verification, TCallbacks> createCallbacks)
        {
            _owner = owner;
            _phoneNumber = phoneNumber;
            Callbacks = createCallbacks(this);
        }

        internal TCallbacks Callbacks { get; }

        internal Task<PhoneVerificationResult> Task => _result.Task;

        public void OnCodeSent(string verificationId, PhoneAuthResendToken resendToken)
        {
            lock(_owner._gate) {
                _result.TrySetResult(new PhoneVerificationResult(verificationId, resendToken, _retrievedCredential.Task));
            }
        }

        public void OnVerificationCompleted(AuthCredential credential)
        {
            lock(_owner._gate) {
                _retrievedCredential.TrySetResult(credential);
                _result.TrySetResult(new PhoneVerificationResult(null, null, _retrievedCredential.Task));
                End();
            }
        }

        public void OnVerificationFailed(Exception exception)
        {
            lock(_owner._gate) {
                _result.TrySetException(exception);
                End();
            }
        }

        /// <summary>
        /// Call this when the native SDK reports the timeout. The deadline timer calls it too, because the native SDK
        /// doesn't always report it.
        /// </summary>
        public void OnTimeout()
        {
            lock(_owner._gate) {
                _result.TrySetException(new TimeoutException(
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
            _result.TrySetCanceled();
            End();
        }

        internal void StartDeadline(TimeSpan deadline)
        {
            _deadlineTimer = _owner._timeProvider.CreateTimer(
                _ => OnTimeout(),
                null,
                deadline,
                Timeout.InfiniteTimeSpan
            );
        }

        private void End()
        {
            _retrievedCredential.TrySetResult(null);
            _deadlineTimer?.Dispose();
            if(_owner._currentVerifications.TryGetValue(_phoneNumber, out var current) && ReferenceEquals(current, this)) {
                _owner._currentVerifications.Remove(_phoneNumber);
            }
        }
    }
}
