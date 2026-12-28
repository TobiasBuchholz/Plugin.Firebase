using Plugin.Firebase.Core.Exceptions;
using Plugin.Firebase.RemoteConfig;
#if ANDROID
using Firebase.RemoteConfig;
using Plugin.Firebase.RemoteConfig.Platforms.Android;
#elif IOS
using Plugin.Firebase.RemoteConfig.Platforms.iOS;
using NativeRemoteConfig = Firebase.RemoteConfig.RemoteConfig;
using NSError = Foundation.NSError;
using NSErrorException = Foundation.NSErrorException;
using NSString = Foundation.NSString;
using NSStringSet = Foundation.NSSet<Foundation.NSString>;
#endif

namespace Plugin.Firebase.IntegrationTests.RemoteConfig;

[Collection("Sequential")]
[TestLogging]
[IntegrationTestFixture(IntegrationTestPackage.RemoteConfig)]
[Preserve(AllMembers = true)]
public sealed class RemoteConfigFixture
{
    [RealFirebaseFact]
    public async Task ensures_it_is_initialized()
    {
        await CrossFirebaseRemoteConfig.Current.EnsureInitializedAsync();
    }

    [RealFirebaseFact]
    public async Task sets_defaults_via_tuples()
    {
        var sut = CrossFirebaseRemoteConfig.Current;
        var millis = DateTimeOffset.Now.ToUnixTimeMilliseconds();

        await sut.SetDefaultsAsync(
            ("some_string", millis.ToString()),
            ("some_long", millis),
            ("some_double", millis),
            ("some_bool", millis % 2 == 0));

        Assert.Equal(millis.ToString(), sut.GetString("some_string"));
        Assert.Equal(millis, sut.GetLong("some_long"));
        Assert.Equal(millis, sut.GetDouble("some_double"));
        Assert.Equal(millis % 2 == 0, sut.GetBoolean("some_bool"));
    }

    [RealFirebaseFact]
    public async Task sets_defaults_via_dictionary()
    {
        var sut = CrossFirebaseRemoteConfig.Current;
        var millis = DateTimeOffset.Now.ToUnixTimeMilliseconds();

        await sut.SetDefaultsAsync(new Dictionary<string, object> {
            { "some_string", millis.ToString() },
            { "some_long", millis },
            { "some_double", millis },
            { "some_bool", millis%2 == 0 }
        });

        Assert.Equal(millis.ToString(), sut.GetString("some_string"));
        Assert.Equal(millis, sut.GetLong("some_long"));
        Assert.Equal(millis, sut.GetDouble("some_double"));
        Assert.Equal(millis % 2 == 0, sut.GetBoolean("some_bool"));
    }

    [RealFirebaseFact]
    public async Task fetches_and_activates_remote_config_at_once()
    {
        var sut = CrossFirebaseRemoteConfig.Current;

        await sut.SetDefaultsAsync(
            ("remote_string", "default_value"),
            ("remote_long", 123L),
            ("remote_double", 12.3),
            ("remote_bool", false));

        await sut.SetRemoteConfigSettingsAsync(new RemoteConfigSettings(minimumFetchInterval: TimeSpan.Zero));
        await sut.FetchAndActivateAsync();

        Assert.Equal("remote_value", sut.GetString("remote_string"));
        Assert.Equal(1337L, sut.GetLong("remote_long"));
        Assert.Equal(13.37, sut.GetDouble("remote_double"));
        Assert.True(sut.GetBoolean("remote_bool"));
    }

    [RealFirebaseFact]
    public async Task fetches_and_activates_remote_config_separately()
    {
        var sut = CrossFirebaseRemoteConfig.Current;

        await sut.SetDefaultsAsync(
            ("remote_string", "default_value"),
            ("remote_long", 123L),
            ("remote_double", 12.3),
            ("remote_bool", false));

        try {
            await sut.FetchAsync(0);
            await sut.ActivateAsync();
        } catch(CrossPlatformFirebaseRemoteConfigException e) {
            Assert.Equal(GetExpectedActivationErrorMessage(), e.InnerException?.Message);
        }

        Assert.Equal("remote_value", sut.GetString("remote_string"));
        Assert.Equal(1337L, sut.GetLong("remote_long"));
        Assert.Equal(13.37, sut.GetDouble("remote_double"));
        Assert.True(sut.GetBoolean("remote_bool"));
    }

    [RealFirebaseFact]
    public void registers_and_disposes_config_update_listener()
    {
        IDisposable? registration = null;

        try {
            registration = CrossFirebaseRemoteConfig.Current.AddOnConfigUpdateListener(
                _ => { },
                _ => { });

            Assert.NotNull(registration);
        }
        finally {
            registration?.Dispose();
        }
    }

#if ANDROID
    [Fact]
    public void android_config_update_listener_maps_updated_keys()
    {
        RemoteConfigUpdate? update = null;
        Exception? error = null;
        var listener = new ConfigUpdateListener(
            x => update = x,
            x => error = x);
        var updatedKeys = new[] { "remote_string", "remote_bool" };

        listener.OnUpdate(ConfigUpdate.Create(updatedKeys));

        Assert.Null(error);
        Assert.NotNull(update);
        Assert.Equal(
            new[] { "remote_bool", "remote_string" },
            update!.UpdatedKeys.OrderBy(x => x).ToArray());
    }

    [Fact]
    public void android_config_update_listener_maps_errors()
    {
        RemoteConfigUpdate? update = null;
        Exception? error = null;
        var listener = new ConfigUpdateListener(
            x => update = x,
            x => error = x);
        using var nativeError = new FirebaseRemoteConfigException(
            "real-time update failed",
            FirebaseRemoteConfigException.Code.ConfigUpdateUnavailable!);

        listener.OnError(nativeError);

        Assert.Null(update);
        var exception = Assert.IsType<CrossPlatformFirebaseRemoteConfigException>(error);
        Assert.Equal("real-time update failed", exception.Message);
        Assert.Equal("com.google.firebase.remoteconfig.FirebaseRemoteConfigException", exception.NativeExceptionTypeName);
        Assert.Equal("CONFIG_UPDATE_UNAVAILABLE", exception.NativeErrorCode);
        Assert.Null(exception.NativeErrorDomain);
        Assert.Same(nativeError, exception.InnerException);
    }

    [Fact]
    public async Task android_wraps_java_argument_exception_for_negative_fetch_timeout()
    {
        // the native settings builder rejects the value before it changes any state
        var settings = new RemoteConfigSettings(fetchTimeout: TimeSpan.FromSeconds(-1));

        var exception = await Assert.ThrowsAsync<CrossPlatformFirebaseRemoteConfigException>(
            () => CrossFirebaseRemoteConfig.Current.SetRemoteConfigSettingsAsync(settings));

        Assert.Equal("java.lang.IllegalArgumentException", exception.NativeExceptionTypeName);
        Assert.IsType<Java.Lang.IllegalArgumentException>(exception.InnerException);
        Assert.Equal(exception.InnerException?.Message, exception.NativeErrorMessage);
        Assert.Null(exception.NativeErrorCode);
        Assert.Null(exception.NativeErrorDomain);
    }
#elif IOS
    [Fact]
    public void ios_config_update_listener_maps_updated_keys()
    {
        using var firstKey = new NSString("remote_string");
        using var secondKey = new NSString("remote_bool");
        using var updatedKeys = new NSStringSet(new[] { firstKey, secondKey });

        var update = ConfigUpdateListener.ToAbstract(updatedKeys);

        Assert.Equal(
            new[] { "remote_bool", "remote_string" },
            update.UpdatedKeys.OrderBy(x => x).ToArray());
    }

    [Fact]
    public void ios_config_update_listener_maps_errors()
    {
        RemoteConfigUpdate? update = null;
        Exception? error = null;
        using var nativeError = new NSError(NativeRemoteConfig.UpdateErrorDomain, new IntPtr(8002));

        ConfigUpdateListener.OnConfigUpdate(null, nativeError, x => update = x, x => error = x);

        Assert.Null(update);
        var exception = Assert.IsType<CrossPlatformFirebaseRemoteConfigException>(error);
        Assert.Equal(nativeError.LocalizedDescription, exception.Message);
        Assert.Equal("NSError", exception.NativeExceptionTypeName);
        Assert.Equal("com.google.remoteconfig.update.ErrorDomain", exception.NativeErrorDomain);
        Assert.Equal("NotFetched", exception.NativeErrorCode);
        var innerException = Assert.IsType<NSErrorException>(exception.InnerException);
        Assert.Same(nativeError, innerException.Error);
    }

    [Theory]
    [InlineData("com.google.remoteconfig.ErrorDomain", 8002, "Throttled")]
    [InlineData("com.google.remoteconfig.update.ErrorDomain", 9999, "9999")]
    [InlineData("remote.config.test", 8002, "8002")]
    public void ios_reads_error_codes_by_domain(string domain, int code, string expected)
    {
        using var nativeDomain = new NSString(domain);
        using var nativeError = new NSError(nativeDomain, new IntPtr(code));

        Assert.Equal(expected, RemoteConfigExceptionFactory.Create(nativeError).NativeErrorCode);
    }

    [Fact]
    public void ios_config_update_listener_ignores_callbacks_without_update_and_error()
    {
        var callbackCount = 0;

        ConfigUpdateListener.OnConfigUpdate(null, null, _ => callbackCount++, _ => callbackCount++);

        Assert.Equal(0, callbackCount);
    }

    [Fact]
    public async Task ios_wraps_errors_from_native_tasks()
    {
        using var nativeError = new NSError(NativeRemoteConfig.ErrorDomain, new IntPtr(8002));
        var nativeException = new NSErrorException(nativeError);

        var exception = await Assert.ThrowsAsync<CrossPlatformFirebaseRemoteConfigException>(
            () => RemoteConfigExceptionFactory.Wrap(() => Task.FromException(nativeException)));

        Assert.Equal("com.google.remoteconfig.ErrorDomain", exception.NativeErrorDomain);
        Assert.Equal("Throttled", exception.NativeErrorCode);
        Assert.Same(nativeException, exception.InnerException);
    }
#endif

    [RealFirebaseFact]
    public void gets_keys_by_prefix()
    {
        var keys = CrossFirebaseRemoteConfig.Current.GetKeysByPrefix("remote").ToList();
        Assert.Equal(4, keys.Count);
        Assert.Contains("remote_string", keys);
        Assert.Contains("remote_long", keys);
        Assert.Contains("remote_double", keys);
        Assert.Contains("remote_bool", keys);
    }

    [RealFirebaseFact]
    public async Task gets_keys_for_empty_prefix()
    {
        var sut = CrossFirebaseRemoteConfig.Current;
        var key = IntegrationTestData.UniqueId("acceptance_empty_prefix").Replace('-', '_');

        await sut.SetDefaultsAsync((key, "default"));

        var keys = sut.GetKeysByPrefix("").ToList();

        Assert.Contains(key, keys);
    }

    [RealFirebaseFact]
    public void returns_default_values_for_missing_keys()
    {
        var sut = CrossFirebaseRemoteConfig.Current;
        var key = IntegrationTestData.UniqueId("missing").Replace('-', '_');

        Assert.False(sut.GetBoolean(key));
        Assert.Equal("", sut.GetString(key));
        Assert.Equal(0L, sut.GetLong(key));
        Assert.Equal(0d, sut.GetDouble(key));
    }

    [RealFirebaseFact]
    public async Task gets_info()
    {
        var sut = CrossFirebaseRemoteConfig.Current;
        var configSettings = new RemoteConfigSettings(TimeSpan.FromSeconds(10), TimeSpan.FromSeconds(30));

        await sut.SetRemoteConfigSettingsAsync(configSettings);
        await sut.FetchAsync();

        var info = sut.Info;
        Assert.Equal(configSettings, info.ConfigSettings);
        Assert.Equal(RemoteConfigFetchStatus.Success, info.LastFetchStatus);
        Assert.NotEqual(default, info.LastFetchTime);
    }

    private static string GetExpectedActivationErrorMessage()
    {
        return DeviceInfo.Platform == DevicePlatform.iOS
            ? "Error Domain=com.google.remoteconfig.ErrorDomain Code=8003 \"(null)\" UserInfo={ActivationFailureReason=Most recently fetched config already activated}"
            : "Android shouldn't throw an exception";
    }
}
