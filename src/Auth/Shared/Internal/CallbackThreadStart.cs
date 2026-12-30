namespace Plugin.Firebase.Auth.Internal;

/// <summary>
/// Starts work on the thread that delivers native callbacks (the main thread on Android), so a start never runs while
/// a callback is being delivered on another thread.
/// </summary>
internal static class CallbackThreadStart
{
    /// <summary>
    /// Runs <paramref name="start"/> right away if the caller is on the callback thread. Otherwise posts it there
    /// without waiting for it, and returns a task that ends like the one <paramref name="start"/> returns, or faults
    /// with what it throws.
    /// </summary>
    public static Task<T> Run<T>(bool isOnCallbackThread, Func<Action, bool> post, Func<Task<T>> start)
    {
        if(isOnCallbackThread) {
            return start();
        }
        // asynchronous continuations: nothing of the caller's runs on the callback thread
        var started = new TaskCompletionSource<Task<T>>(TaskCreationOptions.RunContinuationsAsynchronously);
        var posted = post(() => {
            try {
                started.TrySetResult(start());
            } catch(Exception e) {
                started.TrySetException(e);
            }
        });
        if(!posted) {
            started.TrySetException(
                new InvalidOperationException("The start could not be posted to the thread that delivers the native callbacks.")
            );
        }
        return started.Task.Unwrap();
    }
}