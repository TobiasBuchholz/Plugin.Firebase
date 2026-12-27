namespace Plugin.Firebase.Auth.Internal;

/// <summary>
/// Tracks phone number verification requests whose progress the native SDK reports through callbacks, as Android's
/// <c>PhoneAuthProvider.OnVerificationStateChangedCallbacks</c> does. Each request has its own task and callbacks.
/// Sign-in and link use the code sent to the latest request's phone number, or the last code sent to any number.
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
    /// new verification. Each attach restarts this time. The session ends earlier if native delivers a completion, a
    /// failure or an auto-retrieval timeout for the number.
    /// </summary>
    public static readonly TimeSpan NativeSessionReuseWindow = TimeSpan.FromSeconds(120);

    private readonly object _gate = new();
    private readonly TimeProvider _timeProvider;
    private readonly TimeSpan _timeout;
    private readonly Dictionary<string, TResendToken> _resendTokens = new(StringComparer.Ordinal);
    private readonly Dictionary<string, (string Id, long RequestOrder)> _verificationIds = new(StringComparer.Ordinal);
    // numbers whose code was sent and whose native session hasn't ended since, with the time of that code or of the last
    // call attached to the session
    private readonly Dictionary<string, long> _codeSentSessions = new(StringComparer.Ordinal);
    // requests that may still be pending; finished ones are dropped by the next new request
    private readonly List<Request> _requests = new();
    private readonly Dictionary<string, Request> _latestByNumber = new(StringComparer.Ordinal);
    private long _lastCallOrder;
    private long _lastRequestOrder;
    private Request? _latest;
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
    /// <see cref="Start"/>, so a call that waited there can't replace one that was made later.
    /// </summary>
    public long NextCallOrder()
    {
        return Interlocked.Increment(ref _lastCallOrder);
    }

    /// <summary>
    /// Returns the task of a call for <paramref name="phoneNumber"/> that was made after <paramref name="callOrder"/>
    /// and has already started: the call with <paramref name="callOrder"/> shares its result instead of starting.
    /// Returns null if the call still starts, as a resend does, and as a call does that only a call for another number
    /// overtook. <see cref="Start"/> checks this itself. A call that waited for another thread checks it before it
    /// looks up what its start needs (the activity on Android), so a call that no longer starts can't fail on that.
    /// </summary>
    public Task? GetTaskIfSuperseded(string phoneNumber, long callOrder, bool forceResend = false)
    {
        lock(_gate) {
            return !forceResend && _latestByNumber.TryGetValue(phoneNumber, out var later) && callOrder < later.LastCallOrder
                ? later.Task
                : null;
        }
    }

    /// <summary>
    /// Starts a verification request for <paramref name="phoneNumber"/>, or returns the task of a pending request for the
    /// same number unless <paramref name="forceResend"/> is set.
    /// </summary>
    /// <remarks>
    /// The native SDK can drop a session's callbacks when an activity that was used for it stops (the
    /// <paramref name="host"/> on Android), including the callbacks a later call attached from another activity. A
    /// repeat call for a pending request therefore only skips the native call while <paramref name="host"/> is the host
    /// of the last native call, no host of this request has reported a stop since (see
    /// <see cref="Request.OnHostStopped"/>), and that call is more recent than <see cref="NativeSessionReuseWindow"/>.
    /// Otherwise it runs <paramref name="startNativeVerification"/> again for the same request and restarts its
    /// timeout. That call must not pass a resend token, even if the request is a resend: with one the native SDK would
    /// start a second verification and send another code. Without one it attaches the call to the session it has for the
    /// number, ignores it while a call without a token is still in app verification, or starts a new verification if it
    /// has no session. The earlier callbacks stay valid too and can still complete the request.
    /// <para>
    /// The time limit is needed because a retry can attach to a native session that already reported its result while the
    /// host was stopped. That session never reports again, and only a call after the window replaces it.
    /// </para>
    /// <para>
    /// A repeat call after the code was sent completes at once while the native SDK still has its session for the number:
    /// native attaches the call to that session, sends nothing, and may never report to it, because it reports only to
    /// the first callbacks of a session and drops all of them when an activity stops. The code that was sent stays
    /// usable. Once the session has ended, native starts a new verification and reports to the call, which waits for it.
    /// </para>
    /// <para>
    /// The code of a request also completes the pending ordinary request for its number, because native may never report
    /// to that one: a resend replaces the native session it waits for, and a call made after an earlier request timed out
    /// here can be attached to that request's session.
    /// </para>
    /// <para>
    /// With <paramref name="forceResend"/> the call always is a new request with its own native call, because the native
    /// SDK starts a new verification for every call with a resend token.
    /// </para>
    /// <para>
    /// <paramref name="startNativeVerification"/> receives the request its callbacks report to and whether to pass the
    /// resend token. It runs under the tracker's lock: if it throws, the previous request stays the latest.
    /// </para>
    /// <para>
    /// Call this method on the thread that delivers the native callbacks (the main thread on Android, see
    /// <see cref="CallbackThreadStart"/>). When the native call attaches to a session, it takes the lock the native SDK
    /// holds while it delivers a callback, and the callbacks take the tracker's lock. On two threads those locks would
    /// be taken in opposite order.
    /// </para>
    /// <para>
    /// If a call for the same number made after <paramref name="callOrder"/> has already started, this one returns that
    /// call's task without reaching the native SDK, unless it is a resend. If the later call was for another number,
    /// this one starts, but the later call stays the latest one for sign-in. Without a <paramref name="callOrder"/> the
    /// call counts as made now.
    /// </para>
    /// </remarks>
    public Task Start(
        string phoneNumber,
        object host,
        Action<Request, bool> startNativeVerification,
        long? callOrder = null,
        bool forceResend = false)
    {
        lock(_gate) {
            var order = callOrder ?? NextCallOrder();
            if(GetTaskIfSuperseded(phoneNumber, order, forceResend) is { } superseded) {
                return superseded;
            }
            if(!forceResend && FindPending(phoneNumber) is { } pending) {
                if(!pending.CanStillReportTo(host)) {
                    // no resend token: with one, native would start a second verification and send another code
                    startNativeVerification(pending, false);
                    pending.OnStarted(host);
                }
                SetLatest(pending, order);
                return pending.Task;
            }
            var request = new Request(this, phoneNumber, ++_lastRequestOrder, forceResend);
            startNativeVerification(request, forceResend);
            SetLatest(request, order);
            _requests.RemoveAll(x => !x.IsPending);
            if(!forceResend && HasCodeSentSession(phoneNumber)) {
                // the native call attached to the session and restarted its reuse window
                _codeSentSessions[phoneNumber] = _timeProvider.GetTimestamp();
                request.CompleteWithSentCode();
                return request.Task;
            }
            _requests.Add(request);
            request.OnStarted(host);
            return request.Task;
        }
    }

    /// <summary>
    /// Returns whether the native SDK still has the session of a code sent to <paramref name="phoneNumber"/>, so that an
    /// ordinary call attaches to it instead of sending a new code.
    /// </summary>
    private bool HasCodeSentSession(string phoneNumber)
    {
        return _codeSentSessions.TryGetValue(phoneNumber, out var since)
            && _timeProvider.GetElapsedTime(since) < NativeSessionReuseWindow;
    }

    /// <summary>
    /// Returns the resend token of the last code sent to <paramref name="phoneNumber"/>, or null if there is none.
    /// </summary>
    public TResendToken? GetResendToken(string phoneNumber)
    {
        lock(_gate) {
            return _resendTokens.GetValueOrDefault(phoneNumber);
        }
    }

    /// <summary>
    /// Returns the credential for the latest request: its instant credential if it was verified without a code,
    /// otherwise one created from <paramref name="verificationCode"/> and the verification ID of its number, or the last
    /// verification ID of any number if its number has none.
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
                return instantCredential;
            }
            // until a new code is sent, the previous code stays usable
            verificationId = GetVerificationId(_latest.PhoneNumber)
                ?? _lastVerificationId
                ?? throw new InvalidOperationException(
                    "Phone number verification hasn't produced a verification ID. Await VerifyPhoneNumberAsync before signing in or linking."
                );
        }
        return createCredential(verificationId, verificationCode);
    }

    private string? GetVerificationId(string phoneNumber)
    {
        return _verificationIds.TryGetValue(phoneNumber, out var known) ? known.Id : null;
    }

    /// <summary>
    /// Makes <paramref name="request"/> the latest one for its number, and for sign-in unless a later call for another
    /// number has already started.
    /// </summary>
    private void SetLatest(Request request, long callOrder)
    {
        // a resend that starts after a later call for its number takes that call's place
        var previousOrder = _latestByNumber.TryGetValue(request.PhoneNumber, out var previous) ? previous.LastCallOrder : 0;
        request.LastCallOrder = Math.Max(callOrder, previousOrder);
        _latestByNumber[request.PhoneNumber] = request;
        if(_latest is null || request.LastCallOrder >= _latest.LastCallOrder) {
            _latest = request;
        }
    }

    /// <summary>
    /// Returns the pending request an ordinary call for <paramref name="phoneNumber"/> joins, if any.
    /// </summary>
    private Request? FindPending(string phoneNumber)
    {
        return _latestByNumber.TryGetValue(phoneNumber, out var latest) && latest.IsPending
            ? latest
            : FindPendingOrdinary(phoneNumber);
    }

    /// <summary>
    /// Returns the pending request for <paramref name="phoneNumber"/> that isn't a resend. There is at most one, because
    /// an ordinary call joins it.
    /// </summary>
    private Request? FindPendingOrdinary(string phoneNumber)
    {
        return _requests.Find(x => x.IsPending && !x.IsResend && x.PhoneNumber == phoneNumber);
    }

    /// <summary>
    /// One <c>VerifyPhoneNumberAsync</c> request, including repeat calls while it is pending, and the native callbacks
    /// bound to it.
    /// </summary>
    internal sealed class Request
    {
        private readonly PhoneNumberVerificationTracker<TCredential, TResendToken> _owner;
        private readonly long _order;
        private readonly TaskCompletionSource _completion =
            new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly TaskCompletionSource _nativeSessionEnd =
            new(TaskCreationOptions.RunContinuationsAsynchronously);
        private ITimer? _timeoutTimer;
        private long _lastNativeCall;
        private int _nativeCalls;
        private bool _codeSent;

        internal Request(
            PhoneNumberVerificationTracker<TCredential, TResendToken> owner,
            string phoneNumber,
            long order,
            bool isResend)
        {
            _owner = owner;
            PhoneNumber = phoneNumber;
            _order = order;
            IsResend = isResend;
        }

        public string PhoneNumber { get; }

        public Task Task => _completion.Task;

        /// <summary>
        /// Completes when the native SDK has reported the end of the verification: completed, failed or auto-retrieval
        /// timed out. Until then a later request for the number can depend on this request's callbacks, also after
        /// <see cref="Task"/> timed out.
        /// </summary>
        public Task NativeSessionEnd => _nativeSessionEnd.Task;

        /// <summary>
        /// The host of the latest native call, or null once a host of this request stopped or the request finished.
        /// </summary>
        internal object? Host { get; private set; }

        internal bool IsResend { get; }

        /// <summary>
        /// The order of the latest call that started or joined this request, see <see cref="NextCallOrder"/>.
        /// </summary>
        internal long LastCallOrder { get; set; }

        internal TCredential? InstantCredential { get; private set; }

        internal bool IsPending => !_completion.Task.IsCompleted;

        public void OnCodeSent(string verificationId, TResendToken resendToken)
        {
            lock(_owner._gate) {
                _owner._resendTokens[PhoneNumber] = resendToken;
                _owner._codeSentSessions[PhoneNumber] = _owner._timeProvider.GetTimestamp();
                RememberVerificationId(verificationId);
                _codeSent = true;
                // set if a retry was attached to the previous verification and its SMS was auto-retrieved: the new code
                // replaces that credential
                InstantCredential = null;
                Finish(x => x.TrySetResult());
                CompletePendingOrdinary();
            }
        }

        public void OnVerificationCompleted(TCredential credential)
        {
            lock(_owner._gate) {
                // native has dropped its session for the number, whichever request this callback belongs to
                _owner._codeSentSessions.Remove(PhoneNumber);
                if(!_nativeSessionEnd.TrySetResult()) {
                    return;
                }
                if(!_codeSent) {
                    // completed without a code; once a code was sent, the code is used even if the SMS was auto-retrieved
                    InstantCredential = credential;
                }
                Finish(x => x.TrySetResult());
            }
        }

        public void OnVerificationFailed(Exception exception)
        {
            lock(_owner._gate) {
                _owner._codeSentSessions.Remove(PhoneNumber);
                if(!_nativeSessionEnd.TrySetResult()) {
                    return;
                }
                Finish(x => x.TrySetException(exception));
            }
        }

        public void OnCodeAutoRetrievalTimeOut(string verificationId)
        {
            lock(_owner._gate) {
                _owner._codeSentSessions.Remove(PhoneNumber);
                if(IsResend && !_codeSent && verificationId == _owner.GetVerificationId(PhoneNumber)) {
                    // The previous verification for this number timed out: native attached a retry of this resend to it
                    // because the resend's own verification didn't exist yet. That one reports a new ID.
                    return;
                }
                if(!_nativeSessionEnd.TrySetResult()) {
                    return;
                }
                if(!_codeSent) {
                    // the native SDK attached these callbacks to a session whose onCodeSent had already fired
                    RememberVerificationId(verificationId);
                    _codeSent = true;
                }
                Finish(x => x.TrySetResult());
                CompletePendingOrdinary();
            }
        }

        /// <summary>
        /// Reports that <paramref name="host"/>, a host of one of this request's native calls, stopped, so the next call
        /// for this number must reach the native SDK. That also holds when a later host has taken over, or when an
        /// ordinary request for the number is pending next to this one: calls for one number can share a native session,
        /// and the stop of any of their hosts can drop all of its callbacks.
        /// </summary>
        public void OnHostStopped(object host)
        {
            lock(_owner._gate) {
                Host = null;
                if(_owner.FindPendingOrdinary(PhoneNumber) is { } waiting) {
                    waiting.Host = null;
                }
            }
        }

        internal bool CanStillReportTo(object host)
        {
            return ReferenceEquals(Host, host)
                && _owner._timeProvider.GetElapsedTime(_lastNativeCall) < NativeSessionReuseWindow;
        }

        internal void OnStarted(object host)
        {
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

        /// <summary>
        /// Completes a request that native attached to the session of a code that was already sent. That code is used,
        /// also if native reports to this request later.
        /// </summary>
        internal void CompleteWithSentCode()
        {
            _codeSent = true;
            Finish(x => x.TrySetResult());
        }

        /// <summary>
        /// Completes the pending ordinary request for this number once this request's code was sent: native may report only
        /// to this request, see <see cref="Start"/>.
        /// </summary>
        private void CompletePendingOrdinary()
        {
            if(_owner.FindPendingOrdinary(PhoneNumber) is { } waiting) {
                // a later timeout of an older session it was attached to must not replace the verification ID
                waiting.CompleteWithSentCode();
            }
        }

        private void RememberVerificationId(string verificationId)
        {
            // an earlier request's late code must not replace the ID a later request for this number got
            if(!_owner._verificationIds.TryGetValue(PhoneNumber, out var known) || known.RequestOrder <= _order) {
                _owner._verificationIds[PhoneNumber] = (verificationId, _order);
                // a late timeout that repeats a known ID isn't a newly sent code
                if(known.Id != verificationId) {
                    _owner._lastVerificationId = verificationId;
                }
            }
        }

        private void Finish(Action<TaskCompletionSource> complete)
        {
            Interlocked.Exchange(ref _timeoutTimer, null)?.Dispose();
            complete(_completion);
            lock(_owner._gate) {
                // the latest request of each number is kept and must not keep a finished activity alive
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