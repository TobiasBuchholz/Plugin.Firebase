using Plugin.Firebase.CloudMessaging;
using Plugin.Firebase.CloudMessaging.EventArgs;
using Plugin.Firebase.CloudMessaging.Internal;

namespace Plugin.Firebase.UnitTests.CloudMessaging;

public class NotificationTapRelayTests
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(30);
    // shorter than Timeout, so a blocked subscription fails the test before the subscriber's own wait gives up
    private static readonly TimeSpan SubscriptionTimeout = TimeSpan.FromSeconds(10);
    private readonly object _sender = new();

    [Fact]
    public void raises_a_tap_to_the_current_subscribers()
    {
        var sut = new NotificationTapRelay();
        var first = new List<FCMNotificationTappedEventArgs>();
        var second = new List<FCMNotificationTappedEventArgs>();
        object? sender = null;
        sut.Add(_sender, (s, args) => { sender = s; first.Add(args); });
        sut.Add(_sender, (_, args) => second.Add(args));
        var notification = new FCMNotification(body: "body");

        sut.Raise(_sender, notification);

        Assert.Same(notification, Assert.Single(first).Notification);
        Assert.Same(notification, Assert.Single(second).Notification);
        Assert.Same(_sender, sender);
    }

    [Fact]
    public void keeps_a_tap_for_the_first_subscriber()
    {
        var sut = new NotificationTapRelay();
        var taps = new List<FCMNotificationTappedEventArgs>();
        object? sender = null;
        var notification = new FCMNotification(body: "body");

        sut.Raise(_sender, notification);
        sut.Add(_sender, (s, args) => { sender = s; taps.Add(args); });

        Assert.Same(notification, Assert.Single(taps).Notification);
        Assert.Same(_sender, sender);
    }

    [Fact]
    public void raises_a_kept_tap_to_the_first_subscriber_only()
    {
        var sut = new NotificationTapRelay();
        var first = 0;
        var second = 0;

        sut.Raise(_sender, new FCMNotification(body: "body"));
        sut.Add(_sender, (_, _) => first++);
        sut.Add(_sender, (_, _) => second++);

        Assert.Equal((1, 0), (first, second));
    }

    [Fact]
    public void keeps_only_the_latest_tap()
    {
        var sut = new NotificationTapRelay();
        var taps = new List<FCMNotificationTappedEventArgs>();
        var latest = new FCMNotification(body: "latest");

        sut.Raise(_sender, new FCMNotification(body: "earlier"));
        sut.Raise(_sender, latest);
        sut.Add(_sender, (_, args) => taps.Add(args));

        Assert.Same(latest, Assert.Single(taps).Notification);
    }

    [Fact]
    public void does_not_keep_a_tap_after_the_first_subscriber_throws()
    {
        var sut = new NotificationTapRelay();
        var later = 0;

        sut.Raise(_sender, new FCMNotification(body: "body"));
        Assert.Throws<InvalidOperationException>(
            () => sut.Add(_sender, (_, _) => throw new InvalidOperationException("subscriber failure")));
        sut.Add(_sender, (_, _) => later++);

        Assert.Equal(0, later);
    }

    [Fact]
    public void keeps_a_tap_again_after_the_last_subscriber_is_removed()
    {
        var sut = new NotificationTapRelay();
        var removed = 0;
        var added = 0;
        EventHandler<FCMNotificationTappedEventArgs> handler = (_, _) => removed++;
        sut.Add(_sender, handler);
        sut.Remove(handler);

        sut.Raise(_sender, new FCMNotification(body: "body"));
        sut.Add(_sender, (_, _) => added++);

        Assert.Equal((0, 1), (removed, added));
    }

    [Fact]
    public void keeps_a_tap_when_a_null_subscriber_is_added()
    {
        var sut = new NotificationTapRelay();
        var taps = 0;

        sut.Raise(_sender, new FCMNotification(body: "body"));
        sut.Add(_sender, null!);
        sut.Add(_sender, (_, _) => taps++);

        Assert.Equal(1, taps);
    }

    [Fact]
    public async Task calls_subscribers_without_holding_the_lock()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var sut = new NotificationTapRelay();
        using var entered = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        sut.Add(_sender, (_, _) => {
            entered.Set();
            // if the lock were held here, the subscription below would block until this wait timed out
            Assert.True(release.Wait(Timeout, cancellationToken));
        });

        var raise = Task.Run(() => sut.Raise(_sender, new FCMNotification(body: "body")), cancellationToken);
        Assert.True(entered.Wait(Timeout, cancellationToken));
        try {
            // a subscriber that is still running must not block other threads from subscribing or unsubscribing
            EventHandler<FCMNotificationTappedEventArgs> other = (_, _) => { };
            await Task.Run(() => {
                sut.Add(_sender, other);
                sut.Remove(other);
            }, cancellationToken).WaitAsync(SubscriptionTimeout, cancellationToken);
        }
        finally {
            release.Set();
        }
        await raise.WaitAsync(Timeout, cancellationToken);
    }

    [Fact]
    public void raises_each_tap_once_when_the_first_subscriber_is_added_during_delivery()
    {
        // Without the lock, Raise can see no subscribers, lose the race to Add, and then keep the tap, so the
        // only subscriber never receives it. Both threads start each round together to hit that window.
        const int rounds = 200_000;
        var relays = new NotificationTapRelay[rounds];
        var taps = new int[rounds];
        for(var i = 0; i < rounds; i++) {
            relays[i] = new NotificationTapRelay();
        }
        var notification = new FCMNotification(body: "body");
        var raiseRound = -1;
        var addRound = -1;

        var raising = new Thread(() => {
            for(var i = 0; i < rounds; i++) {
                SpinUntil(() => Volatile.Read(ref addRound) >= i - 1);
                Volatile.Write(ref raiseRound, i);
                relays[i].Raise(_sender, notification);
            }
        });
        var adding = new Thread(() => {
            for(var i = 0; i < rounds; i++) {
                var round = i;
                SpinUntil(() => Volatile.Read(ref raiseRound) >= round);
                relays[i].Add(_sender, (_, _) => Interlocked.Increment(ref taps[round]));
                Volatile.Write(ref addRound, i);
            }
        });
        raising.Start();
        adding.Start();
        // generous, because the two threads hand over to each other every round and a busy machine slows that down
        var joinTimeout = TimeSpan.FromMinutes(2);
        Assert.True(raising.Join(joinTimeout));
        Assert.True(adding.Join(joinTimeout));

        var missed = Enumerable.Range(0, rounds).Count(i => taps[i] != 1);
        Assert.Equal(0, missed);
    }

    private static void SpinUntil(Func<bool> condition)
    {
        var spin = new SpinWait();
        while(!condition()) {
            spin.SpinOnce(sleep1Threshold: -1);
        }
    }
}
