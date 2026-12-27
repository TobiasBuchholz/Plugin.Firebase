#if ANDROID || IOS
#if ANDROID
using NativeException = Firebase.FirebaseException;
#else
using NativeException = Foundation.NSErrorException;
#endif

namespace Plugin.Firebase.Installations;

internal static partial class InstallationsExceptionFactory
{
    public static async Task Wrap(Func<Task> operation)
    {
        try {
            await operation();
        } catch(NativeException exception) {
            throw Create(exception);
#if ANDROID
        } catch(Java.IO.IOException exception) {
            throw Create(exception);
#endif
        }
    }

    public static async Task<T> Wrap<T>(Func<Task<T>> operation)
    {
        try {
            return await operation();
        } catch(NativeException exception) {
            throw Create(exception);
#if ANDROID
        } catch(Java.IO.IOException exception) {
            throw Create(exception);
#endif
        }
    }
}
#endif