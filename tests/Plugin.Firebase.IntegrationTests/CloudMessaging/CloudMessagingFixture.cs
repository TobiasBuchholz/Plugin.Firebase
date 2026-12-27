using Plugin.Firebase.CloudMessaging;
using Plugin.Firebase.CloudMessaging.EventArgs;

namespace Plugin.Firebase.IntegrationTests.CloudMessaging
{
    [Collection("Sequential")]
    [TestLogging]
    [IntegrationTestFixture(IntegrationTestPackage.CloudMessaging)]
    [Preserve(AllMembers = true)]
    public sealed class CloudMessagingFixture
    {
        [Fact]
        public async Task raises_notification_received_for_synthetic_notification()
        {
            var sut = CrossFirebaseCloudMessaging.Current;
            using var notificationReceived = new EventProbe<FCMNotificationReceivedEventArgs>(
                handler => sut.NotificationReceived += handler,
                handler => sut.NotificationReceived -= handler);

            sut.OnNotificationReceived(new FCMNotification(
                data: new Dictionary<string, string> {
                    { "title", "Synthetic title" },
                    { "body", "Synthetic body" },
                    { "is_silent_in_foreground", "true" },
                    { "custom", "value" }
                }));

            var args = await notificationReceived.WaitAsync(
                IntegrationTestTimeouts.ShortCallback,
                "synthetic notification delivery");

            Assert.Equal("Synthetic title", args.Notification.Title);
            Assert.Equal("Synthetic body", args.Notification.Body);
            Assert.True(args.Notification.IsSilentInForeground);
            Assert.Equal("value", args.Notification.Data["custom"]);
        }

        [Fact]
        public async Task replays_notification_tap_when_handler_is_registered_late()
        {
            var sut = (FirebaseCloudMessagingImplementation) CrossFirebaseCloudMessaging.Current;
            var expectedNotification = new FCMNotification(
                body: "Tapped body",
                title: "Tapped title",
                data: new Dictionary<string, string> { { "source", "kept" } });
            // no subscriber yet, so the tap is kept
            sut.OnNotificationTapped(expectedNotification);

            using var notificationTapped = new EventProbe<FCMNotificationTappedEventArgs>(
                handler => sut.NotificationTapped += handler,
                handler => sut.NotificationTapped -= handler);

            var args = await notificationTapped.WaitAsync(
                IntegrationTestTimeouts.ShortCallback,
                "late notification tap replay");

            Assert.Equal("Tapped title", args.Notification.Title);
            Assert.Equal("Tapped body", args.Notification.Body);
            Assert.Equal("kept", args.Notification.Data["source"]);
        }

        [Fact]
        public void does_not_replay_kept_tap_again_after_first_subscriber_throws()
        {
            var sut = (FirebaseCloudMessagingImplementation) CrossFirebaseCloudMessaging.Current;
            sut.OnNotificationTapped(new FCMNotification(body: "Kept body", title: "Kept title"));
            var throwingCalls = 0;
            var laterTaps = new List<FCMNotificationTappedEventArgs>();
            EventHandler<FCMNotificationTappedEventArgs> throwing = (_, _) => {
                throwingCalls++;
                throw new InvalidOperationException("subscriber failure");
            };
            EventHandler<FCMNotificationTappedEventArgs> later = (_, args) => laterTaps.Add(args);

            try {
                var exception = Assert.Throws<InvalidOperationException>(() => sut.NotificationTapped += throwing);
                sut.NotificationTapped += later;

                Assert.Equal("subscriber failure", exception.Message);
                Assert.Equal(1, throwingCalls);
                Assert.Empty(laterTaps);
            }
            finally {
                sut.NotificationTapped -= later;
                sut.NotificationTapped -= throwing;
            }
        }

        [Fact]
        public async Task raises_each_tap_once_when_the_first_subscriber_is_added_during_delivery()
        {
            var sut = (FirebaseCloudMessagingImplementation) CrossFirebaseCloudMessaging.Current;
            const int rounds = 200;

            for(var round = 0; round < rounds; round++) {
                var taps = 0;
                EventHandler<FCMNotificationTappedEventArgs> handler = (_, _) => Interlocked.Increment(ref taps);
                using var start = new Barrier(2);

                try {
                    var delivery = Task.Run(() => {
                        start.SignalAndWait();
                        sut.OnNotificationTapped(new FCMNotification(body: "Racing body"));
                    });
                    var subscription = Task.Run(() => {
                        start.SignalAndWait();
                        sut.NotificationTapped += handler;
                    });
                    await Task.WhenAll(delivery, subscription).WaitAsync(IntegrationTestTimeouts.ShortCallback);

                    // raised directly or replayed, but never left kept for a second subscriber
                    Assert.Equal(1, Volatile.Read(ref taps));
                }
                finally {
                    sut.NotificationTapped -= handler;
                }
            }
        }

#if FCM_INSTALLATION_ID_ENABLED
        [RealFirebaseOptInFact(IntegrationTestOptions.RunFcmRegistrationTestsEnvironmentVariableName, skipIosSimulator: true)]
        public async Task registers_and_reports_the_same_installation_id_on_repeat_registration()
        {
            var sut = CrossFirebaseCloudMessaging.Current;
            var installationId = await RegisterAndReceiveInstallationIdAsync(sut);

            Assert.False(string.IsNullOrWhiteSpace(installationId));
            Assert.Equal(installationId, await RegisterAndReceiveInstallationIdAsync(sut));

            using var tokenChanged = new EventProbe<FCMTokenChangedEventArgs>(
                handler => sut.TokenChanged += handler,
                handler => sut.TokenChanged -= handler);
            await sut.CheckIfValidAsync();
            await sut.OnTokenRefreshAsync();
            Assert.False(tokenChanged.IsCompleted);
        }

        private static async Task<string> RegisterAndReceiveInstallationIdAsync(IFirebaseCloudMessaging sut)
        {
            using var registered = new EventProbe<FCMRegistrationReceivedEventArgs>(
                handler => sut.RegistrationReceived += handler,
                handler => sut.RegistrationReceived -= handler);

            await sut.RegisterAsync().WaitForTestAsync(
                IntegrationTestTimeouts.LongCallback, "FCM installation ID registration");
            var args = await registered.WaitAsync(
                IntegrationTestTimeouts.LongCallback, "FCM installation ID registration event");
            return args.InstallationId;
        }
#else
        [RealFirebaseOptInFact(IntegrationTestOptions.RunFcmTokenTestsEnvironmentVariableName, skipIosSimulator: true)]
        public async Task gets_token_raises_token_changed_and_manages_topic_when_enabled()
        {
            var sut = CrossFirebaseCloudMessaging.Current;
            using var tokenChanged = new EventProbe<FCMTokenChangedEventArgs>(
                handler => sut.TokenChanged += handler,
                handler => sut.TokenChanged -= handler);
            var topic = IntegrationTestData.UniqueId("acceptance");

            var token = await sut.GetTokenAsync();
            await sut.OnTokenRefreshAsync();
            var args = await tokenChanged.WaitAsync(
                IntegrationTestTimeouts.LongCallback,
                "FCM token refresh event");
            await sut.CheckIfValidAsync();
            await sut.SubscribeToTopicAsync(topic);
            await sut.UnsubscribeFromTopicAsync(topic);

            Assert.False(string.IsNullOrWhiteSpace(token));
            Assert.False(string.IsNullOrWhiteSpace(args.Token));
        }
#endif

        [RealFirebaseOptInFact(IntegrationTestOptions.RunFcmDeliveryTestsEnvironmentVariableName, skipIosSimulator: true)]
        public async Task receives_real_push_delivery_when_enabled()
        {
            var sut = CrossFirebaseCloudMessaging.Current;
            using var notificationReceived = new EventProbe<FCMNotificationReceivedEventArgs>(
                handler => sut.NotificationReceived += handler,
                handler => sut.NotificationReceived -= handler);

#if FCM_INSTALLATION_ID_ENABLED
            var installationId = await RegisterAndReceiveInstallationIdAsync(sut);
            TestLog.Write($"[FCM INSTALLATION ID] {installationId}");
#else
            var token = await sut.GetTokenAsync();
            TestLog.Write($"[FCM TOKEN] {token}");
#endif
            var args = await notificationReceived.WaitAsync(
                IntegrationTestTimeouts.FcmDelivery,
                "real FCM push delivery");
            Assert.NotNull(args.Notification);
        }
    }
}