using Plugin.Firebase.Analytics;
using Plugin.Firebase.Auth;
using Plugin.Firebase.CloudMessaging;
using Plugin.Firebase.Crashlytics;
using Plugin.Firebase.Installations;

namespace Plugin.Firebase.UnitTests;

public class CrossFirebaseDisposeReferenceAssemblyTests
{
    [Fact]
    public void analytics_dispose_is_safe_in_reference_assembly()
    {
        AssertDisposeIsSafe(() => CrossFirebaseAnalytics.IsSupported, CrossFirebaseAnalytics.Dispose);
    }

    [Fact]
    public void auth_dispose_is_safe_in_reference_assembly()
    {
        AssertDisposeIsSafe(() => CrossFirebaseAuth.IsSupported, CrossFirebaseAuth.Dispose);
    }

    [Fact]
    public void cloud_messaging_dispose_is_safe_in_reference_assembly()
    {
        AssertDisposeIsSafe(() => CrossFirebaseCloudMessaging.IsSupported, CrossFirebaseCloudMessaging.Dispose);
    }

    [Fact]
    public void crashlytics_dispose_is_safe_in_reference_assembly()
    {
        AssertDisposeIsSafe(() => CrossFirebaseCrashlytics.IsSupported, CrossFirebaseCrashlytics.Dispose);
    }

    [Fact]
    public void installations_dispose_is_safe_in_reference_assembly()
    {
        AssertDisposeIsSafe(() => CrossFirebaseInstallations.IsSupported, CrossFirebaseInstallations.Dispose);
    }

    private static void AssertDisposeIsSafe(Func<bool> isSupported, Action dispose)
    {
        // Without a support check
        dispose();

        Assert.False(isSupported());
        dispose();
        dispose();

        Assert.False(isSupported());
    }
}