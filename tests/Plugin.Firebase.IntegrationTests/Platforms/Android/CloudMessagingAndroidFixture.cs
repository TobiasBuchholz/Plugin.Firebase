using Android.Content;
using Android.OS;
using Firebase.Messaging;
using Plugin.Firebase.CloudMessaging;
using Plugin.Firebase.CloudMessaging.EventArgs;
using Plugin.Firebase.CloudMessaging.Platforms.Android;
using Plugin.Firebase.CloudMessaging.Platforms.Android.Extensions;

namespace Plugin.Firebase.IntegrationTests.CloudMessaging;

[Collection("Sequential")]
[TestLogging]
[IntegrationTestFixture(IntegrationTestPackage.CloudMessaging)]
[Preserve(AllMembers = true)]
public sealed class CloudMessagingAndroidFixture
{
    private const string NotificationEnabledKey = "gcm.n.e";
    private const string NotificationChannelIdKey = "gcm.n.android_channel_id";

    [Fact]
    public async Task forwards_the_installation_id_from_the_messaging_service()
    {
        var sut = CrossFirebaseCloudMessaging.Current;
        using var registration = new EventProbe<FCMRegistrationReceivedEventArgs>(
            handler => sut.RegistrationReceived += handler,
            handler => sut.RegistrationReceived -= handler);
        using var service = new MyFirebaseMessagingService();
        const string installationId = "synthetic-installation-id";

        service.OnRegistered(installationId);

        var args = await registration.WaitAsync(IntegrationTestTimeouts.ShortCallback, "Android FCM registration callback");
        Assert.Equal(installationId, args.InstallationId);
    }

    [Fact]
    public async Task forwards_the_unregistered_installation_id_from_the_messaging_service()
    {
        var sut = CrossFirebaseCloudMessaging.Current;
        using var unregistration = new EventProbe<FCMUnregistrationReceivedEventArgs>(
            handler => sut.UnregistrationReceived += handler,
            handler => sut.UnregistrationReceived -= handler);
        using var service = new MyFirebaseMessagingService();
        const string installationId = "synthetic-installation-id";

        service.OnUnregistered(installationId);

        var args = await unregistration.WaitAsync(IntegrationTestTimeouts.ShortCallback, "Android FCM unregistration callback");
        Assert.Equal(installationId, args.InstallationId);
    }

    [Fact]
    public void maps_android_channel_id_from_remote_message()
    {
        const string expectedChannelId = "plugin-firebase-test-alerts";
        using var payload = CreateRemoteNotificationPayload(expectedChannelId);
        using var remoteMessage = new RemoteMessage(payload);

        var nativeNotification = remoteMessage.GetNotification();
        var notification = remoteMessage.ToFCMNotification();

        Assert.NotNull(nativeNotification);
        Assert.Equal(expectedChannelId, nativeNotification?.ChannelId);
        Assert.Equal(expectedChannelId, notification.ChannelId);
        Assert.Equal("Channel title", notification.Title);
        Assert.Equal("Channel body", notification.Body);
        Assert.Equal("value", notification.Data["custom"]);
        Assert.DoesNotContain(NotificationChannelIdKey, notification.Data.Keys);
    }

    [Fact]
    public void forwards_android_channel_id_to_foreground_notification_action()
    {
        const string expectedChannelId = "plugin-firebase-test-alerts";
        using var payload = CreateRemoteNotificationPayload(expectedChannelId);
        using var remoteMessage = new RemoteMessage(payload);
        var notification = remoteMessage.ToFCMNotification();
        FCMNotification? capturedNotification = null;
        FirebaseCloudMessagingImplementation.ShowLocalNotificationAction = value => capturedNotification = value;

        try {
            CrossFirebaseCloudMessaging.Current.OnNotificationReceived(notification);

            Assert.Same(notification, capturedNotification);
            Assert.Equal(expectedChannelId, capturedNotification?.ChannelId);
        }
        finally {
            FirebaseCloudMessagingImplementation.ShowLocalNotificationAction = null;
        }
    }

    [Fact]
    public void preserves_android_channel_id_through_notification_bundle_round_trip()
    {
        const string expectedChannelId = "plugin-firebase-test-alerts";
        using var payload = CreateRemoteNotificationPayload(expectedChannelId);
        using var remoteMessage = new RemoteMessage(payload);
        var notification = remoteMessage.ToFCMNotification();

        using var bundle = notification.ToBundle();
        var roundTrippedNotification = bundle.ToFCMNotification();

        Assert.Equal(expectedChannelId, roundTrippedNotification.ChannelId);
        Assert.Equal("Channel title", roundTrippedNotification.Title);
        Assert.Equal("Channel body", roundTrippedNotification.Body);
        Assert.Equal("value", roundTrippedNotification.Data["custom"]);
    }

    [Fact]
    public void round_trips_a_notification_without_data_through_the_notification_bundle()
    {
        var notification = new FCMNotification(body: "Local body", title: "Local title");

        using var bundle = notification.ToBundle();
        var roundTrippedNotification = bundle.ToFCMNotification();

        Assert.Equal(("Local body", "Local title"), (roundTrippedNotification.Body, roundTrippedNotification.Title));
        Assert.Null(roundTrippedNotification.Data);
    }

    [Fact]
    public void round_trips_null_data_values_through_the_notification_bundle()
    {
        var notification = new FCMNotification(
            body: "Local body",
            title: "Local title",
            data: new Dictionary<string, string> { { "route", null! }, { "flag", "False" } });

        using var bundle = notification.ToBundle();
        var roundTrippedNotification = bundle.ToFCMNotification();

        // a null value used to come back as the string "False"
        Assert.True(roundTrippedNotification.Data.ContainsKey("route"));
        Assert.Null(roundTrippedNotification.Data["route"]);
        Assert.Equal("False", roundTrippedNotification.Data["flag"]);
    }

    [Fact]
    public void leaves_android_channel_id_null_when_remote_message_omits_it()
    {
        using var payload = CreateRemoteNotificationPayload(channelId: null);
        using var remoteMessage = new RemoteMessage(payload);

        var nativeNotification = remoteMessage.GetNotification();
        var notification = remoteMessage.ToFCMNotification();

        Assert.NotNull(nativeNotification);
        Assert.Null(nativeNotification?.ChannelId);
        Assert.Null(notification.ChannelId);
    }

    [Fact]
    public void silent_foreground_notification_suppresses_android_local_notification_action()
    {
        var wasInvoked = false;
        FirebaseCloudMessagingImplementation.ShowLocalNotificationAction = _ => wasInvoked = true;

        try {
            CrossFirebaseCloudMessaging.Current.OnNotificationReceived(
                new FCMNotification(
                    data: new Dictionary<string, string> {
                        { "title", "Silent" },
                        { "body", "No local notification" },
                        { "is_silent_in_foreground", "true" }
                    }));

            Assert.False(wasInvoked);
        }
        finally {
            FirebaseCloudMessagingImplementation.ShowLocalNotificationAction = null;
        }
    }

    [Fact]
    public void raises_tap_once_when_remote_notification_intent_is_handled_twice()
    {
        using var intent = CreateRemoteTapIntent();
        var extras = GetExtras(intent);
        var taps = new List<FCMNotificationTappedEventArgs>();
        using var subscription = SubscribeToTaps(taps.Add);

        FirebaseCloudMessagingImplementation.OnNewIntent(intent);
        // an activity that is recreated passes the same intent again
        FirebaseCloudMessagingImplementation.OnNewIntent(intent);

        var tap = Assert.Single(taps);
        Assert.Equal(("Remote body", "Remote title"), (tap.Notification.Body, tap.Notification.Title));
        Assert.Equal("orders/42", tap.Notification.Data["route"]);
        // the payload stays on the intent for the app to read, with nothing added to it
        Assert.Equal(extras, GetExtras(intent));
    }

    [Fact]
    public void raises_tap_once_when_remote_notification_intent_is_handled_again_as_a_copy()
    {
        using var intent = CreateRemoteTapIntent();
        // Android starts a finished activity again with a new copy of its original intent
        using var copy = new Intent(intent);
        var taps = new List<FCMNotificationTappedEventArgs>();
        using var subscription = SubscribeToTaps(taps.Add);

        FirebaseCloudMessagingImplementation.OnNewIntent(intent);
        FirebaseCloudMessagingImplementation.OnNewIntent(copy);

        Assert.Single(taps);
    }

    [Fact]
    public void raises_tap_for_another_remote_message_in_an_intent_copied_from_a_handled_one()
    {
        using var firstIntent = CreateRemoteTapIntent();
        var taps = new List<FCMNotificationTappedEventArgs>();
        using var subscription = SubscribeToTaps(taps.Add);
        FirebaseCloudMessagingImplementation.OnNewIntent(firstIntent);
        using var secondIntent = new Intent(firstIntent);
        secondIntent.PutExtra(RemoteMessageIdKey, CreateRemoteMessageId());
        secondIntent.PutExtra("route", "orders/43");

        FirebaseCloudMessagingImplementation.OnNewIntent(secondIntent);
        FirebaseCloudMessagingImplementation.OnNewIntent(secondIntent);
        FirebaseCloudMessagingImplementation.OnNewIntent(firstIntent);

        Assert.Equal(new[] { "orders/42", "orders/43" }, taps.Select(x => x.Notification.Data["route"]));
        Assert.Equal(GetExtras(secondIntent).Keys.Order(), taps[1].Notification.Data.Keys.Order());
    }

    [Fact]
    public void raises_tap_once_when_local_notification_intent_is_handled_twice()
    {
        using var intent = new Intent();
        using var bundle = new FCMNotification(
            body: "Local body",
            title: "Local title",
            data: new Dictionary<string, string> { { "route", "orders/42" } }).ToBundle();
        intent.PutExtra(FirebaseCloudMessagingImplementation.IntentKeyFCMNotification, bundle);
        var taps = new List<FCMNotificationTappedEventArgs>();
        using var subscription = SubscribeToTaps(taps.Add);

        FirebaseCloudMessagingImplementation.OnNewIntent(intent);
        FirebaseCloudMessagingImplementation.OnNewIntent(intent);

        var tap = Assert.Single(taps);
        Assert.Equal(("Local body", "Local title"), (tap.Notification.Body, tap.Notification.Title));
        Assert.Equal("orders/42", tap.Notification.Data["route"]);
    }

    [Fact]
    public void raises_tap_for_a_local_notification_intent_without_data()
    {
        using var intent = new Intent();
        // a local notification made without a data payload, as with new FCMNotification(body, title)
        using var bundle = new FCMNotification(body: "Local body", title: "Local title").ToBundle();
        intent.PutExtra(FirebaseCloudMessagingImplementation.IntentKeyFCMNotification, bundle);
        var taps = new List<FCMNotificationTappedEventArgs>();
        using var subscription = SubscribeToTaps(taps.Add);

        FirebaseCloudMessagingImplementation.OnNewIntent(intent);
        FirebaseCloudMessagingImplementation.OnNewIntent(intent);

        var tap = Assert.Single(taps);
        Assert.Equal(("Local body", "Local title"), (tap.Notification.Body, tap.Notification.Title));
        Assert.Null(tap.Notification.Data);
    }

    [Fact]
    public void raises_local_tap_for_an_intent_copied_from_a_handled_remote_intent()
    {
        using var remoteIntent = CreateRemoteTapIntent();
        var taps = new List<FCMNotificationTappedEventArgs>();
        using var subscription = SubscribeToTaps(taps.Add);
        FirebaseCloudMessagingImplementation.OnNewIntent(remoteIntent);
        // an app can build the tap intent of a local notification from its activity's intent, which is handled by now
        using var localIntent = new Intent(remoteIntent);
        using var bundle = new FCMNotification(
            body: "Local body",
            title: "Local title",
            data: new Dictionary<string, string> { { "route", "orders/43" } }).ToBundle();
        localIntent.PutExtra(FirebaseCloudMessagingImplementation.IntentKeyFCMNotification, bundle);

        FirebaseCloudMessagingImplementation.OnNewIntent(localIntent);
        FirebaseCloudMessagingImplementation.OnNewIntent(localIntent);

        Assert.Equal(2, taps.Count);
        Assert.Equal("Remote body", taps[0].Notification.Body);
        Assert.Equal("Local body", taps[1].Notification.Body);
        Assert.Equal("orders/43", taps[1].Notification.Data["route"]);
    }

    [Fact]
    public void raises_remote_tap_with_null_for_an_extra_without_a_value()
    {
        using var intent = CreateRemoteTapIntent();
        intent.PutExtra("campaign", (string?) null);
        intent.PutExtra("silent", false);
        var taps = new List<FCMNotificationTappedEventArgs>();
        using var subscription = SubscribeToTaps(taps.Add);

        FirebaseCloudMessagingImplementation.OnNewIntent(intent);

        var tap = Assert.Single(taps);
        Assert.Null(tap.Notification.Data["campaign"]);
        // a boolean extra still reads as its text
        Assert.Equal("False", tap.Notification.Data["silent"]);
        Assert.Equal("orders/42", tap.Notification.Data["route"]);
    }

    [Fact]
    public void does_not_raise_remote_tap_again_after_subscriber_throws()
    {
        using var intent = CreateRemoteTapIntent();
        var calls = 0;
        using var subscription = SubscribeToTaps(_ => {
            calls++;
            throw new InvalidOperationException("subscriber failure");
        });

        var exception = Assert.Throws<InvalidOperationException>(() => FirebaseCloudMessagingImplementation.OnNewIntent(intent));
        FirebaseCloudMessagingImplementation.OnNewIntent(intent);

        Assert.Equal("subscriber failure", exception.Message);
        Assert.Equal(1, calls);
    }

    [Fact]
    public void replays_kept_remote_tap_once_when_intent_is_handled_twice_before_first_subscriber()
    {
        using var intent = CreateRemoteTapIntent();
        var taps = new List<FCMNotificationTappedEventArgs>();

        // no subscriber yet, as when the tap starts the app
        FirebaseCloudMessagingImplementation.OnNewIntent(intent);
        FirebaseCloudMessagingImplementation.OnNewIntent(intent);
        using var subscription = SubscribeToTaps(taps.Add);
        FirebaseCloudMessagingImplementation.OnNewIntent(intent);

        var tap = Assert.Single(taps);
        Assert.Equal("orders/42", tap.Notification.Data["route"]);
    }

    [Fact]
    public void ignores_a_null_intent_and_an_intent_without_a_notification()
    {
        using var intent = new Intent();
        intent.PutExtra("route", "orders/42");
        var taps = new List<FCMNotificationTappedEventArgs>();
        using var subscription = SubscribeToTaps(taps.Add);

        // an activity can be started without an intent that concerns notifications at all
        FirebaseCloudMessagingImplementation.OnNewIntent(null!);
        FirebaseCloudMessagingImplementation.OnNewIntent(intent);

        Assert.Empty(taps);
    }

    private const string RemoteMessageIdKey = "google.message_id";

    // the plugin remembers handled message IDs for the whole process, so every test needs its own
    private static string CreateRemoteMessageId()
    {
        return $"0:{Guid.NewGuid():N}";
    }

    private static Dictionary<string, string?> GetExtras(Intent intent)
    {
        return intent.Extras!.KeySet()!.ToDictionary(x => x, x => intent.GetStringExtra(x));
    }

    // the extras the system tray notification of a remote message puts on the launch intent
    private static Intent CreateRemoteTapIntent()
    {
        var intent = new Intent();
        intent.PutExtra(RemoteMessageIdKey, CreateRemoteMessageId());
        intent.PutExtra("title", "Remote title");
        intent.PutExtra("body", "Remote body");
        intent.PutExtra("route", "orders/42");
        return intent;
    }

    private static TapSubscription SubscribeToTaps(Action<FCMNotificationTappedEventArgs> onTapped)
    {
        return new TapSubscription(onTapped);
    }

    private sealed class TapSubscription : IDisposable
    {
        private readonly EventHandler<FCMNotificationTappedEventArgs> _handler;

        public TapSubscription(Action<FCMNotificationTappedEventArgs> onTapped)
        {
            _handler = (_, args) => onTapped(args);
            CrossFirebaseCloudMessaging.Current.NotificationTapped += _handler;
        }

        public void Dispose()
        {
            CrossFirebaseCloudMessaging.Current.NotificationTapped -= _handler;
        }
    }

    private static Bundle CreateRemoteNotificationPayload(string? channelId)
    {
        var payload = new Bundle();
        payload.PutString(NotificationEnabledKey, "1");
        payload.PutString("gcm.n.title", "Channel title");
        payload.PutString("gcm.n.body", "Channel body");
        payload.PutString("custom", "value");

        if(channelId != null) {
            payload.PutString(NotificationChannelIdKey, channelId);
        }

        return payload;
    }
}