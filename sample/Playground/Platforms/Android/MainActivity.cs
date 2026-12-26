using Android;
using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.OS;
using Android.Runtime;
using AndroidX.Core.App;
using AndroidX.Core.Content;
using Plugin.Firebase.CloudMessaging;
using System.Runtime.Versioning;

namespace Playground;

// Activity attribute is not needed since MainActivity gets registered
// in AndroidManifest.xml because of the Firebase Dynamic Link feature
public class MainActivity : MauiAppCompatActivity
{
    protected override void OnCreate(Bundle savedInstanceState)
    {
        base.OnCreate(savedInstanceState);
        // a restored activity gets its original intent again, whose notification tap was already handled
        if(savedInstanceState == null) {
            HandleIntent(Intent);
        }
        CreateNotificationChannelIfNeeded();
        RequestPushNotificationsPermission();
    }

    private static void HandleIntent(Intent intent)
    {
        FirebaseCloudMessagingImplementation.OnNewIntent(intent);
    }

    private void RequestPushNotificationsPermission()
    {
        if(OperatingSystem.IsAndroidVersionAtLeast(33)) {
            RequestPostNotificationsPermission();
        }
    }

    [SupportedOSPlatform("android33.0")]
    private void RequestPostNotificationsPermission()
    {
        if(ContextCompat.CheckSelfPermission(this, Manifest.Permission.PostNotifications) != Permission.Granted) {
            ActivityCompat.RequestPermissions(this, new[] { Manifest.Permission.PostNotifications }, 0);
        }
    }

    private void CreateNotificationChannelIfNeeded()
    {
        if(OperatingSystem.IsAndroidVersionAtLeast(26)) {
            CreateNotificationChannel();
        }
    }

    [SupportedOSPlatform("android26.0")]
    private void CreateNotificationChannel()
    {
        var channelId = $"{PackageName}.general";
        var notificationManager = (NotificationManager) GetSystemService(NotificationService);
        var channel = new NotificationChannel(channelId, "General", NotificationImportance.Default);
        notificationManager.CreateNotificationChannel(channel);
        FirebaseCloudMessagingImplementation.ChannelId = channelId;
        FirebaseCloudMessagingImplementation.SmallIconRef = Resource.Drawable.ic_push_small;
    }

    public override void OnRequestPermissionsResult(int requestCode, string[] permissions, [GeneratedEnum] Permission[] grantResults)
    {
        Platform.OnRequestPermissionsResult(requestCode, permissions, grantResults);
        base.OnRequestPermissionsResult(requestCode, permissions, grantResults);
    }

    protected override void OnNewIntent(Intent intent)
    {
        base.OnNewIntent(intent);
        HandleIntent(intent);
    }
}