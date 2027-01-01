#if ANDROID || IOS
namespace Plugin.Firebase.Installations;

internal static partial class InstallationsExceptionFactory
{
    public static async Task Wrap(Func<Task> operation)
    {
        try {
            await operation();
        } catch(Exception exception) when(IsNativeInstallationsException(exception)) {
            throw Create(exception);
        }
    }

    public static async Task<T> Wrap<T>(Func<Task<T>> operation)
    {
        try {
            return await operation();
        } catch(Exception exception) when(IsNativeInstallationsException(exception)) {
            throw Create(exception);
        }
    }
}
#endif