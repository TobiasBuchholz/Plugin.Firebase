#if ANDROID
using Firebase.AppCheck.Debug;
using Firebase.AppCheck.Internal;
using Firebase.AppCheck.PlayIntegrity;
#endif
using Plugin.Firebase.AppCheck;

namespace Plugin.Firebase.IntegrationTests.AppCheck
{
    internal static class AppCheckAssertions
    {
        // Reads the factory held by the native SDK, so provider changes are checked against native
        // state rather than the options the plugin last accepted.
        public static void InstalledAndroidProviderFactoryIs(AppCheckProviderType provider)
        {
#if ANDROID
            Java.Lang.Object expected = provider switch {
                AppCheckProviderType.Debug => DebugAppCheckProviderFactory.Instance,
                AppCheckProviderType.PlayIntegrity => PlayIntegrityAppCheckProviderFactory.Instance,
                _ => throw new ArgumentOutOfRangeException(nameof(provider), provider, "Android has no factory for this provider.")
            };
            var appCheck = Assert.IsAssignableFrom<DefaultFirebaseAppCheck>(
                global::Firebase.AppCheck.FirebaseAppCheck.GetInstance(global::Firebase.FirebaseApp.Instance));
            var installed = Assert.IsAssignableFrom<Java.Lang.Object>(appCheck.InstalledAppCheckProviderFactory);

            Assert.Equal(expected.Class.Name, installed.Class.Name);
#else
            throw new PlatformNotSupportedException("Installed App Check provider factories are only inspectable on Android.");
#endif
        }

        // iOS has no getter for the installed factory, but FIRAppCheck.initWithApp: returns nil without one, so the
        // native instance of the default app shows whether a factory was in place when the app was configured.
        public static void IosDefaultAppCheckInstanceMatches(AppCheckProviderType provider)
        {
#if IOS
            global::Firebase.AppCheck.AppCheck? appCheck = global::Firebase.AppCheck.AppCheck.SharedInstance;

            if(provider == AppCheckProviderType.Disabled) {
                Assert.Null(appCheck);
            } else {
                Assert.NotNull(appCheck);
            }
#else
            throw new PlatformNotSupportedException("The native iOS App Check instance is only inspectable on iOS.");
#endif
        }

        // Sends the selector through the Objective-C runtime, as FIRAppCheck.initWithApp: does while an app is being
        // configured. A C# call wouldn't show whether the native SDK can call the factory.
        public static void IosAppAttestFactoryCreatesNativeProvider()
        {
#if IOS
            var factory = Assert.IsAssignableFrom<Foundation.NSObject>(
                FirebaseAppCheckImplementation.CreateProviderFactory(AppCheckProviderType.AppAttest));
            var selector = new ObjCRuntime.Selector("createProviderWithApp:");

            Assert.True(factory.RespondsToSelector(selector), "The App Attest factory doesn't implement createProviderWithApp:.");
            Assert.IsType<global::Firebase.AppCheck.AppAttestProvider>(
                factory.PerformSelector(selector, global::Firebase.Core.App.DefaultInstance));
#else
            throw new PlatformNotSupportedException("The native App Attest provider factory only exists on iOS.");
#endif
        }
    }
}