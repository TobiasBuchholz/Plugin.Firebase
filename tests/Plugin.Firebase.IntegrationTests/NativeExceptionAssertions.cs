using Plugin.Firebase.Core.Exceptions;

namespace Plugin.Firebase.IntegrationTests;

internal static class NativeExceptionAssertions
{
    // A Java exception that isn't a Firebase one: it has a type and a message, but no error code or domain.
    public static void JavaIllegalArgument(CrossPlatformFirebaseException exception)
    {
        Assert.Equal("java.lang.IllegalArgumentException", exception.NativeExceptionTypeName);
        Assert.Equal("Java.Lang.IllegalArgumentException", exception.InnerException?.GetType().FullName);
        Assert.Equal(exception.InnerException?.Message, exception.NativeErrorMessage);
        Assert.Null(exception.NativeErrorCode);
        Assert.Null(exception.NativeErrorDomain);
    }
}
