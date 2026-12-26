namespace Plugin.Firebase.Auth.Internal;

/// <summary>
/// Tracks phone number verification requests whose progress the native SDK reports through callbacks, as Android's
/// <c>PhoneAuthProvider.OnVerificationStateChangedCallbacks</c> does. Each request has its own task and callbacks, and
/// only the latest request's callbacks change the state that sign-in and link read. The one exception is an earlier
/// request for the same number whose native call the latest request may depend on, see
/// <see cref="Request.MayDependOnNativeCallOf"/>.
/// </summary>
/// <typeparam name="TCredential">The native phone auth credential type.</typeparam>
/// <typeparam name="TResendToken">The native token that forces a new verification for a phone number.</typeparam>
internal sealed class PhoneNumberVerificationTracker<TCredential, TResendToken>
    where TCredential : class
    where TResendToken : class
{
    /// <summary>
    /// How long a request waits for the native SDK to report a sent code, a completed verification or a failure. The wait
    /// includes any reCAPTCHA challenge the native SDK shows before it sends the code.
    /// </summary>
    public static readonly TimeSpan DefaultTimeout = TimeSpan.FromMinutes(5);

    /// <summary>
    /// How long Android's native SDK attaches a repeat call for a number to its existing session instead of starting a
    /// new verification. Each attach restarts this time.
    /// </summary>
    public static readonly TimeSpan NativeSessionReuseWindow = TimeSpan.FromSeconds(120);

    private readonly object _gate = new();
    private readonly TimeProvider _timeProvider;
    private readonly TimeSpan _timeout;
    private readonly Dictionary<string, TResendToken> _resendTokens = new(StringComparer.Ordinal);
    private readonly Dictionary<string, (string Id, long RequestOrder)> _verificationIds = new(StringComparer.Ordinal);
    // Mirrors the native SDK's per-number map, which it checks for a call without a resend token. Like there, a failure,
    // completion or auto-retrieval timeout removes the number, and using a phone credential removes all.
    private readonly Dictionary<string, AppVerification> _appVerifications = new(StringComparer.Ordinal);
    private long _lastCallOrder;
    private long _latestStartedCallOrder;
    private Request? _latest;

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
    /// <see cref="Start"/>, so a call that waited there can't replace one that was made later.
    /// </summary>
    public long NextCallOrder()
    {
        return Interlocked.Increment(ref _lastCallOrder);
    }

    /// <summary>
    /// Starts a verification request for <paramref name="phoneNumber"/>, or returns the task of the latest request if it
    /// is for the same number and still pending.
    /// </summary>
    /// <remarks>
    /// The native SDK can drop a session's callbacks when an activity that was used for it stops (the
    /// <paramref name="host"/> on Android), including the callbacks a later call attached from another activity. A
    /// repeat call for a pending request therefore only skips the native call while <paramref name="host"/> is the host
    /// of the last native call, no host of this request has reported a stop since (see
    /// <see cref="Request.OnHostStopped"/>), and that call is more recent than <see cref="NativeSessionReuseWindow"/>.
    /// Otherwise it runs <paramref name="startNativeVerification"/> again for the same request and restarts its
    /// timeout. That call gets no resend token: with one the native SDK would start a second verification and send
    /// another code. Without one it attaches the call to the session it has for the number, ignores it while a call
    /// without a token is still in app verification, or starts a new verification if it has no session. The earlier
    /// callbacks stay valid too and can still complete the request.
    /// <para>
    /// The time limit is needed because a retry can attach to a native session that already reported its result while the
    /// host was stopped. That session never reports again, and only a call after the window replaces it.
    /// </para>
    /// <para>
    /// <paramref name="startNativeVerification"/> receives the request its callbacks report to and, for a new request,
    /// the resend token from the last code sent to this number, if any. It runs under the tracker's lock: if it throws,
    /// the previous request stays the latest.
    /// </para>
    /// <para>
    /// Call this method on the thread that delivers the native callbacks (the main thread on Android, see
    /// <see cref="CallbackThreadStart"/>). When the native call attaches to a session, it takes the lock the native SDK
    /// holds while it delivers a callback, and the callbacks take the tracker's lock. On two threads those locks would
    /// be taken in opposite order.
    /// </para>
    /// <para>
    /// If a call made after <paramref name="callOrder"/> has already started, this one doesn't reach the native SDK: it
    /// returns the latest request's task if that is for the same number, otherwise a canceled task. Without a
    /// <paramref name="callOrder"/> the call counts as made now.
    /// </para>
    /// </remarks>
    public Task Start(
        string phoneNumber,
        object host,
        Action<Request, TResendToken?> startNativeVerification,
        long? callOrder = null)
    {
        lock(_gate) {
            var order = callOrder ?? NextCallOrder();
            if(_latest is { } later && order < _latestStartedCallOrder) {
                return later.PhoneNumber == phoneNumber
                    ? later.Task
                    : Task.FromCanceled(new CancellationToken(canceled: true));
            }
            if(_latest is { IsPending: true } pending && pending.PhoneNumber == phoneNumber) {
                if(!pending.CanStillReportTo(host)) {
                    // no resend token: with one, native would start a second verification and send another code
                    startNativeVerification(pending, null);
                    pending.OnStarted(host, passedResendToken: false);
                }
                _latestStartedCallOrder = order;
                return pending.Task;
            }
            _resendTokens.TryGetValue(phoneNumber, out var resendToken);
            var previous = _latest;
            var request = new Request(this, phoneNumber, order, hasResendToken: resendToken is not null);
            if(_verificationIds.TryGetValue(phoneNumber, out var previousVerification)) {
                // until the new code is sent, the previous code for this number stays usable
                request.VerificationId = previousVerification.Id;
            }
            _latest = request;
            try {
                startNativeVerification(request, resendToken);
            } catch {
                _latest = previous;
                throw;
            }
            _latestStartedCallOrder = order;
            previous?.Cancel();
            request.OnStarted(host, passedResendToken: resendToken is not null);
            return request.Task;
        }
    }

    /// <summary>
    /// Returns the credential for the latest request: its instant credential if it was verified without a code,
    /// otherwise one created from its verification ID and <paramref name="verificationCode"/>.
    /// </summary>
    public TCredential GetCredential(
        string verificationCode,
        Func<string, string, TCredential> createCredential)
    {
        string verificationId;
        lock(_gate) {
            if(_latest is null) {
                throw new InvalidOperationException(
                    "VerifyPhoneNumberAsync must be called before GetCredentialAsync."
                );
            }
            if(_latest.InstantCredential is { } instantCredential) {
                _appVerifications.Clear();
                return instantCredential;
            }
            verificationId = _latest.VerificationId
                ?? throw new InvalidOperationException(
                    "Phone number verification hasn't produced a verification ID. Await VerifyPhoneNumberAsync before signing in or linking."
                );
        }
        var credential = createCredential(verificationId, verificationCode);
        lock(_gate) {
            // using the credential makes the native SDK forget all numbers, even if sign-in then fails
            _appVerifications.Clear();
        }
        return credential;
    }

    /// <summary>
    /// A native call without a resend token that started an app verification. Until
    /// <see cref="NativeSessionReuseWindow"/> has passed since then, the native SDK ignores further such calls for the
    /// number, so only the callbacks of this one report.
    /// </summary>
    private sealed record AppVerification(long StartedAt);

    /// <summary>
    /// One <c>VerifyPhoneNumberAsync</c> request, including repeat calls while it is pending, and the native callbacks
    /// bound to it.
    /// </summary>
    internal sealed class Request
    {
        private readonly PhoneNumberVerificationTracker<TCredential, TResendToken> _owner;
        private readonly long _order;
        private readonly bool _hasResendToken;
        private readonly TaskCompletionSource _completion =
            new(TaskCreationOptions.RunContinuationsAsynchronously);
        private ITimer? _timeoutTimer;
        private long _lastNativeCall;
        private AppVerification? _appVerification;
        private int _nativeCalls;
        private bool _codeSent;
        private bool _ended;

        internal Request(
            PhoneNumberVerificationTracker<TCredential, TResendToken> owner,
            string phoneNumber,
            long order,
            bool hasResendToken)
        {
            _owner = owner;
            PhoneNumber = phoneNumber;
            _order = order;
            _hasResendToken = hasResendToken;
        }

        public string PhoneNumber { get; }

        public Task Task => _completion.Task;

        /// <summary>
        /// The host of the latest native call, or null once a host of this request stopped or the request finished.
        /// </summary>
        internal object? Host { get; private set; }

        internal string? VerificationId { get; set; }

        internal TCredential? InstantCredential { get; private set; }

        internal bool IsPending => !_completion.Task.IsCompleted;

        private bool IsLatest => ReferenceEquals(_owner._latest, this);

        /// <summary>
        /// The latest request if this earlier one has to pass its result on to it, otherwise null.
        /// </summary>
        private Request? DependentRequest =>
            _owner._latest is { } latest && latest.MayDependOnNativeCallOf(this) ? latest : null;

        public void OnCodeSent(string verificationId, TResendToken resendToken)
        {
            lock(_owner._gate) {
                // any token for this number makes the next request for it start a new native verification
                _owner._resendTokens[PhoneNumber] = resendToken;
                RememberVerificationId(verificationId);
                if(!IsLatest) {
                    DependentRequest?.OnCodeSent(verificationId, resendToken);
                    return;
                }
                VerificationId = verificationId;
                _codeSent = true;
                // set if a retry was attached to the previous verification and its SMS was auto-retrieved: the new code
                // replaces that credential
                InstantCredential = null;
            }
            Finish(x => x.TrySetResult());
        }

        public void OnVerificationCompleted(TCredential credential)
        {
            lock(_owner._gate) {
                _owner._appVerifications.Remove(PhoneNumber);
                if(_ended) {
                    return;
                }
                _ended = true;
                if(!IsLatest) {
                    DependentRequest?.OnVerificationCompleted(credential);
                    return;
                }
                if(!_codeSent) {
                    // completed without a code; once a code was sent, the code is used even if the SMS was auto-retrieved
                    InstantCredential = credential;
                }
            }
            Finish(x => x.TrySetResult());
        }

        public void OnVerificationFailed(Exception exception)
        {
            lock(_owner._gate) {
                _owner._appVerifications.Remove(PhoneNumber);
                if(_ended) {
                    return;
                }
                _ended = true;
                if(!IsLatest) {
                    DependentRequest?.OnVerificationFailed(exception);
                    return;
                }
            }
            Finish(x => x.TrySetException(exception));
        }

        public void OnCodeAutoRetrievalTimeOut(string verificationId)
        {
            lock(_owner._gate) {
                _owner._appVerifications.Remove(PhoneNumber);
                if(!IsLatest || _ended) {
                    return;
                }
                if(!_codeSent && verificationId == VerificationId) {
                    // The previous verification for this number timed out: native attached a repeat call to it because
                    // this request's own verification didn't exist yet. That one reports a new ID.
                    return;
                }
                _ended = true;
                if(!_codeSent) {
                    // the native SDK attached these callbacks to a session whose onCodeSent had already fired
                    RememberVerificationId(verificationId);
                    VerificationId = verificationId;
                    _codeSent = true;
                }
            }
            Finish(x => x.TrySetResult());
        }

        /// <summary>
        /// Reports that <paramref name="host"/>, a host of one of this request's native calls, stopped, so the next call
        /// for this number must reach the native SDK. That also holds when a later host has taken over: the hosts of
        /// one request can share a native session, and the stop of any of them can drop all of its callbacks.
        /// </summary>
        public void OnHostStopped(object host)
        {
            lock(_owner._gate) {
                Host = null;
            }
        }

        /// <summary>
        /// Whether the native SDK may have ignored this request's native call because <paramref name="earlier"/>, a
        /// request for the same number, was still in app verification. Then only the earlier request's callbacks report.
        /// </summary>
        /// <remarks>
        /// That can happen if the user goes from one number to another and back. A request that started a verification
        /// of its own doesn't depend on an earlier one, whose result must not end it. That is any request with a resend
        /// token, and one whose native call came after the native SDK had forgotten the earlier app verification.
        /// </remarks>
        internal bool MayDependOnNativeCallOf(Request earlier)
        {
            return IsPending
                && !_hasResendToken
                && _appVerification is not null
                && ReferenceEquals(_appVerification, earlier._appVerification);
        }

        /// <summary>
        /// Records which app verification a native call without a resend token belongs to: the one the native SDK still
        /// has for the number, otherwise a new one.
        /// </summary>
        private void JoinAppVerification()
        {
            var now = _owner._timeProvider.GetTimestamp();
            if(!_owner._appVerifications.TryGetValue(PhoneNumber, out var current)
                || _owner._timeProvider.GetElapsedTime(current.StartedAt, now) >= NativeSessionReuseWindow) {
                current = new AppVerification(now);
                _owner._appVerifications[PhoneNumber] = current;
            }
            _appVerification = current;
        }

        internal bool CanStillReportTo(object host)
        {
            return ReferenceEquals(Host, host)
                && _owner._timeProvider.GetElapsedTime(_lastNativeCall) < NativeSessionReuseWindow;
        }

        internal void OnStarted(object host, bool passedResendToken)
        {
            if(!passedResendToken) {
                JoinAppVerification();
            }
            if(IsPending) {
                Host = host;
                // an attach happens inside the native call, so by the end of this window the attached session's has ended too
                _lastNativeCall = _owner._timeProvider.GetTimestamp();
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

        internal void Cancel()
        {
            Finish(x => x.TrySetCanceled());
        }

        private void RememberVerificationId(string verificationId)
        {
            // an earlier request's late code must not replace the ID a later request for this number got
            if(!_owner._verificationIds.TryGetValue(PhoneNumber, out var known) || known.RequestOrder <= _order) {
                _owner._verificationIds[PhoneNumber] = (verificationId, _order);
            }
        }

        private void Finish(Action<TaskCompletionSource> complete)
        {
            Interlocked.Exchange(ref _timeoutTimer, null)?.Dispose();
            complete(_completion);
            lock(_owner._gate) {
                // the latest request is kept for sign-in and must not keep a finished activity alive
                Host = null;
            }
        }

        private void OnTimeout(int nativeCall)
        {
            // no clock comparison: the timer firing is the deadline
            var exception = new TimeoutException(
                $"Phone number verification reported no sent code, completion or failure within {_owner._timeout.TotalSeconds:0} seconds. The native SDK may have dropped its callbacks, for example because the app went to the background before the code was sent. Call VerifyPhoneNumberAsync again."
            );
            lock(_owner._gate) {
                // finishes under the lock, so a retry can't restart the timeout between the check and the completion
                if(nativeCall == _nativeCalls) {
                    Finish(x => x.TrySetException(exception));
                }
            }
        }
    }
}