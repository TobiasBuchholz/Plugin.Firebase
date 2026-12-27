using Plugin.Firebase.Core.Exceptions;
using Plugin.Firebase.Installations;
#if ANDROID
using Firebase.Installations;
#elif IOS
using Foundation;
#endif

namespace Plugin.Firebase.IntegrationTests.Installations;

public partial class InstallationsFixture
{
    [Fact]
    public async Task propagates_unrelated_exceptions_and_cancellation()
    {
        var failure = new InvalidOperationException("unrelated");
        var actual = await Assert.ThrowsAsync<InvalidOperationException>(
            () => InstallationsExceptionFactory.Wrap(() => Task.FromException<string>(failure))
        );
        Assert.Same(failure, actual);

        var token = new CancellationToken(canceled: true);
        var canceled = await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => InstallationsExceptionFactory.Wrap(() => Task.FromCanceled(token))
        );
        Assert.Equal(token, canceled.CancellationToken);
    }

#if ANDROID
    [AndroidFact]
    public async Task preserves_android_installations_status()
    {
        var native = new FirebaseInstallationsException("unavailable", FirebaseInstallationsException.Status.Unavailable!);
        var error = await Assert.ThrowsAsync<CrossPlatformFirebaseInstallationsException>(
            () => InstallationsExceptionFactory.Wrap(() => Task.FromException<string>(native))
        );

        Assert.Same(native, error.InnerException);
        Assert.Equal("com.google.firebase.installations.FirebaseInstallationsException", error.NativeExceptionTypeName);
        Assert.Null(error.NativeErrorDomain);
        Assert.Equal("UNAVAILABLE", error.NativeErrorCode);
        Assert.Equal(native.Message, error.NativeErrorMessage);
    }

    [AndroidFact]
    public async Task wraps_android_firebase_failure_without_status()
    {
        var native = new global::Firebase.FirebaseException("failure");
        var error = await Assert.ThrowsAsync<CrossPlatformFirebaseInstallationsException>(
            () => InstallationsExceptionFactory.Wrap(() => Task.FromException(native))
        );

        Assert.Same(native, error.InnerException);
        Assert.Null(error.NativeErrorCode);
    }

    [AndroidFact]
    public async Task preserves_non_firebase_java_failure()
    {
        var native = new Java.IO.IOException("failure");
        var actual = await Assert.ThrowsAsync<Java.IO.IOException>(
            () => InstallationsExceptionFactory.Wrap(() => Task.FromException(native))
        );
        Assert.Same(native, actual);
    }
#elif IOS
    [IosFact]
    public async Task preserves_ios_installations_code_and_domain()
    {
        var native = new NSErrorException(new NSError(new NSString("com.firebase.installations"), 2));
        var error = await Assert.ThrowsAsync<CrossPlatformFirebaseInstallationsException>(
            () => InstallationsExceptionFactory.Wrap(() => Task.FromException<string>(native))
        );

        Assert.Same(native, error.InnerException);
        Assert.Equal("NSError", error.NativeExceptionTypeName);
        Assert.Equal("com.firebase.installations", error.NativeErrorDomain);
        Assert.Equal("ServerUnreachable", error.NativeErrorCode);
        Assert.Equal(native.Error.LocalizedDescription, error.NativeErrorMessage);
    }

    [IosFact]
    public async Task uses_numeric_codes_for_unknown_ios_errors_and_other_domains()
    {
        foreach(var (domain, code, expected) in new[] { ("com.firebase.installations", -42, "-42"), ("other", 2, "2") }) {
            var native = new NSErrorException(new NSError(new NSString(domain), code));
            var error = await Assert.ThrowsAsync<CrossPlatformFirebaseInstallationsException>(
                () => InstallationsExceptionFactory.Wrap(() => Task.FromException(native))
            );

            Assert.Same(native, error.InnerException);
            Assert.Equal(domain, error.NativeErrorDomain);
            Assert.Equal(expected, error.NativeErrorCode);
        }
    }
#endif
}