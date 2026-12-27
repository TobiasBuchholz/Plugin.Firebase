# Cloud Messaging

Firebase Cloud Messaging offers a broad range of messaging options and capabilities. I invite you to read the following [documentation](https://firebase.google.com/docs/cloud-messaging/customize-messages/set-message-type) to have a better understanding about notification messages and data messages and what you can do with them using FCM's options.

## Installation
### Nuget
[![NuGet](https://img.shields.io/nuget/v/plugin.firebase.cloud_messaging.svg?maxAge=86400&style=flat)](https://www.nuget.org/packages/Plugin.Firebase.CloudMessaging/)

> Install-Package Plugin.Firebase.CloudMessaging

## Setup

- Follow the instructions for the [basic setup](https://github.com/TobiasBuchholz/Plugin.Firebase/blob/master/README.md#basic-setup)
- Enable Cloud Messaging at your project in the [Firebase Console](https://console.firebase.google.com/)
- Add the following line of code after calling `CrossFirebase.Initialize()`:
```c#
#if IOS
  FirebaseCloudMessagingImplementation.Initialize();
#endif
```
- Subscribe to `Error` before running the platform check.

```c#
await CrossFirebaseCloudMessaging.Current.CheckIfValidAsync();
```

On Android this checks Google Play services and can refresh the token in token mode. On iOS it starts an authorization request and returns before the callback. Completion does not confirm permission or registration. Check notification authorization separately through Android's notification settings and runtime permission APIs or the iOS notification center's `GetNotificationSettingsAsync()`.

### iOS specifics
- Go to [developers.apple.com](https://developer.apple.com/) -> Certificates, Identifiers & Profiles -> enable Push Notifications in your provisioning profile, download and double tap it
- [Create and upload APNs authentication key](https://firebase.google.com/docs/cloud-messaging/ios/client#upload_your_apns_authentication_key) to your project in the [Firebase Console](https://console.firebase.google.com/)
- Enable Push Notifications in your apps `Entitlements.plist`:
```xml
  <key>aps-environment</key>
  <string>development</string>
```
- For testing launch the app without the debugger, otherwise the push notification may not be received
- For more specific instructions take a look at the official [Firebase documentation](https://firebase.google.com/docs/cloud-messaging/ios/client?hl=en)


### Android specifics
- The Android Firebase Messaging dependency supplies the receiver through manifest merging. Remove any old `FirebaseInstanceIdInternalReceiver` and `FirebaseInstanceIdReceiver` declarations you copied from earlier setup instructions.
- Call `FirebaseCloudMessagingImplementation.OnNewIntent(intent)` from `MainActivity.OnCreate(...)` and `MainActivity.OnNewIntent(...)`. In `OnCreate`, skip the call when Android restores the activity, because it then passes the original intent again and an old tap could be raised a second time:
```c#
  protected override void OnCreate(Bundle savedInstanceState)
  {
      base.OnCreate(savedInstanceState);
      if(savedInstanceState == null) {
          FirebaseCloudMessagingImplementation.OnNewIntent(Intent);
      }
  }

  protected override void OnNewIntent(Intent intent)
  {
      base.OnNewIntent(intent);
      FirebaseCloudMessagingImplementation.OnNewIntent(intent);
  }
```

- Create the [notification channel](https://developer.android.com/develop/ui/compose/notifications/channels) and set the plugin's static `ChannelId` in [`Application.OnCreate`](https://developer.android.com/reference/android/app/Application#onCreate()) on each process start. Android can start the messaging service for a data-only message without creating an activity. In a MAUI app, put this override in `Platforms/Android/MainApplication.cs` with `Android.App` and `Plugin.Firebase.CloudMessaging` imported.

```csharp
public override void OnCreate()
{
    base.OnCreate();

    if(!OperatingSystem.IsAndroidVersionAtLeast(26)) {
        return;
    }

    var channelId = $"{PackageName}.general";
    var manager = (NotificationManager) GetSystemService(NotificationService)!;
    var channel = new NotificationChannel(channelId, "General", NotificationImportance.Default);
    manager.CreateNotificationChannel(channel);
    FirebaseCloudMessagingImplementation.ChannelId = channelId;
}
```

#### Android `FirebaseMessagingService`
`Plugin.Firebase.CloudMessaging` includes a default Android `FirebaseMessagingService` that handles the `com.google.firebase.MESSAGING_EVENT` intent and raises the plugin notification/token events. The next release sets `android:exported="false"` for this service. Cloud Messaging 4.0.1 registers it as exported.

Most apps should not add a second `FirebaseMessagingService`. Multiple services with the same FCM intent can produce duplicate notifications or make message handling depend on manifest merge details.

Override only `OnMessageReceived` to keep the plugin's `OnNewToken` handling. The next release also forwards installation registration events through the inherited `OnRegistered` and `OnUnregistered` callbacks. Keep your service non-exported.

```c#
using Android.App;
using Android.Content;
using Firebase.Messaging;
using Plugin.Firebase.CloudMessaging.Platforms.Android;

[Service(Exported = false)]
[IntentFilter(new[] { "com.google.firebase.MESSAGING_EVENT" })]
public class PushNotificationFirebaseMessagingService : MyFirebaseMessagingService
{
    public override void OnMessageReceived(RemoteMessage message)
    {
        // Handle the message here. Call base.OnMessageReceived(message) only if you also
        // want the plugin to raise NotificationReceived and handle local display.
    }
}
```

Then remove the plugin-provided generated service from your app manifest. Build once and inspect the merged `android/AndroidManifest.xml` under `obj/<Configuration>/<TargetFramework>/` (check the runtime-specific subdirectory if present) to find the generated Java service name, then remove that service with manifest merge tooling:

```xml
<manifest
  xmlns:android="http://schemas.android.com/apk/res/android"
  xmlns:tools="http://schemas.android.com/tools">
  <application>
    <service
      android:name="crc64d2dcc2805d51c0a8.MyFirebaseMessagingService"
      tools:node="remove" />
  </application>
</manifest>
```

The `crc...` prefix is generated by .NET for Android and can change if the service namespace or assembly changes, so verify it from your build output when upgrading.

#### Customize local push notifications
In Cloud Messaging 4.0.1, use the same `channelId` you set in `MainApplication.OnCreate` for both examples below.

The next release adds `FCMNotification.ChannelId`. To use a sender-specified channel, replace `channelId` in the builder with `notification.ChannelId ?? channelId`. When the Android service receives a message, this property contains the raw notification channel ID specified by the sender. It is `null` when the sender omitted the channel, for data-only messages, and on iOS or other non-Android targets. The property does not validate that the channel exists and does not apply Firebase's manifest or default-channel fallback, so create every channel before using it and retain an app-configured fallback.

##### Overriding `FirebaseCloudMessagingImplementation.NotificationBuilderProvider`:

```c#
FirebaseCloudMessagingImplementation.NotificationBuilderProvider = notification => {
    return new NotificationCompat.Builder(context, channelId)
        .SetSmallIcon(Android.Resource.Drawable.SymDefAppIcon)
        .SetContentTitle(notification.Title)
        .SetContentText(notification.Body)
        .SetPriority(NotificationCompat.PriorityDefault)
        .SetAutoCancel(true);
};
```

##### Setting `FirebaseCloudMessagingImplementation.ShowLocalNotificationAction`:

```c#
FirebaseCloudMessagingImplementation.ShowLocalNotificationAction = notification => {

    var intent = PackageManager.GetLaunchIntentForPackage(PackageName);
    intent.PutExtra(FirebaseCloudMessagingImplementation.IntentKeyFCMNotification, notification.ToBundle());
    intent.SetFlags(ActivityFlags.ClearTop | ActivityFlags.SingleTop);

    var pendingIntent = PendingIntent.GetActivity(context, 0, intent, PendingIntentFlags.Immutable | PendingIntentFlags.UpdateCurrent);
    var builder = new NotificationCompat.Builder(context, channelId)
        .SetSmallIcon(Android.Resource.Drawable.SymDefAppIcon)
        .SetContentTitle(notification.Title)
        .SetContentText(notification.Body)
        .SetPriority(NotificationCompat.PriorityDefault)
        .SetAutoCancel(true);

    var notificationManager = (NotificationManager) GetSystemService(NotificationService);
    notificationManager.Notify(123, builder.SetContentIntent(pendingIntent).Build());
};
```

You can find more specific instructions for android at the official [Firebase documentation](https://firebase.google.com/docs/cloud-messaging/android/client?hl=en)

## Usage

### Registration tokens (default)

With the default app configuration, use `GetTokenAsync()` to read the FCM registration token and `TokenChanged` to track updates. Store the current token on your app server and use the token target when sending messages to that app instance.

On iOS, Cloud Messaging 4.0.1 reads the cached token and throws if none is available. In the next release, `GetTokenAsync()` depends on the APNs device token. While it is not set, the native token fetch fails, so `GetTokenAsync()` returns the token the native SDK has cached, if there is one. Once it is set, `GetTokenAsync()` awaits the native token fetch, which can need a network connection. A failed fetch faults the returned task with a `FirebaseException` that has the native error as its `InnerException`. See the [Firebase documentation](https://firebase.google.com/docs/cloud-messaging/ios/get-started).

### Firebase Installation ID registration (opt-in)

> **Next Cloud Messaging release** — The registration methods, events and platform switches in this section require the next release. With 4.0.1, use [registration tokens](#registration-tokens-default).

To switch to FID-based registration, add the following to the `<application>` element in the app's Android manifest.

```xml
<meta-data android:name="firebase_messaging_installation_id_enabled" android:value="true" />
```

On iOS, add this to the app's `Info.plist` and keep the existing APNs setup and plugin initialization.

```xml
<key>FirebaseMessagingInstallationIdEnabled</key>
<true/>
```

Subscribe after Firebase Core setup and before calling `RegisterAsync()`. Subscribe before Cloud Messaging initialization where possible to receive callbacks from auto-initialization. The plugin forwards callbacks on the native callback thread.

```csharp
var messaging = CrossFirebaseCloudMessaging.Current;
messaging.RegistrationReceived += (_, args) => SaveInstallationId(args.InstallationId);

// After platform messaging setup, including APNs registration on iOS.
await messaging.RegisterAsync();
```

`RegisterAsync()` reports completion or failure of the native operation. `RegistrationReceived` supplies the FID that Firebase registered for FCM. Firebase can report the same ID again after an explicit registration or report a new ID after rotation. Update your backend when the event fires and use `Message.Fid` in Firebase Admin .NET 3.6.0 or later for direct sends. If you disable Firebase Messaging auto-initialization, call `RegisterAsync()` explicitly at the appropriate point in your app startup. See [Firebase registration management](https://firebase.google.com/docs/cloud-messaging/manage-tokens) and [Firebase Admin .NET release notes](https://firebase.google.com/support/release-notes/admin/dotnet).

In FID mode, use `RegistrationReceived` in place of `TokenChanged` and `RegisterAsync()` in place of fetching an FCM token. The plugin doesn't raise `TokenChanged` in FID mode, including from `CheckIfValidAsync()` and `OnTokenRefreshAsync()`. Reading the installation ID alone does not register it for messaging.

`UnregisterAsync()` removes the installation's FCM registration. `UnregistrationReceived` supplies the FID. With auto-initialization enabled, Firebase can register the installation again on a later launch ([Android](https://firebase.google.com/docs/reference/android/com/google/firebase/messaging/FirebaseMessaging#unregister()), [iOS](https://github.com/firebase/firebase-ios-sdk/blob/12.19.0/FirebaseMessaging/Sources/Public/FirebaseMessaging/FIRMessaging.h#L373-L384)).

If your backend associates users with FIDs, remove that association separately on sign-out. Decide independently whether to unregister the installation and handle later `RegistrationReceived` events according to the current session.

For a custom Android messaging service, derive from `MyFirebaseMessagingService` and call its base `OnRegistered` and `OnUnregistered` implementations to forward the events. On iOS the plugin's Messaging delegate forwards the events.

### Receiving notifications

Android's default plugin service raises `NotificationReceived` for messages delivered to `OnMessageReceived`, including data-only messages. On iOS the plugin raises this event automatically only for foreground presentation through `willPresentNotification`. Handle [silent pushes](https://firebase.google.com/docs/cloud-messaging/ios/receive-messages) in your app delegate.

When [Android displays a background notification](https://firebase.google.com/docs/cloud-messaging/android/receive-messages#backgrounded), the plugin builds `NotificationTapped` from the launch intent. In the next release, `FCMNotification.ChannelId` is null for these taps. To populate `Title`, `Body` and `ImageUrl`, repeat those values as `title`, `body` and `image_url` in the data payload. `Data` includes all extras, including SDK keys such as `google.message_id`. Taps on plugin-generated local notifications use the plugin's own bundle instead.

See the event interface and sample implementation.

- [src/.../IFirebaseCloudMessaging.cs](https://github.com/TobiasBuchholz/Plugin.Firebase/blob/master/src/CloudMessaging/Shared/IFirebaseCloudMessaging.cs)
- [sample/.../PushNotificationService.cs](https://github.com/TobiasBuchholz/Plugin.Firebase/blob/master/sample/Playground/Common/Services/PushNotification/PushNotificationService.cs)

On iOS only, `NotificationTapped` puts the native `UNNotificationResponse.ActionIdentifier` in `e.Notification.Data["ActionIdentifier"]`, both for an immediate tap and for a cold-start tap kept until the first subscriber is added, and it overwrites a sender-supplied `ActionIdentifier` data key. Android doesn't set this key, so check for it with `TryGetValue` in shared code.

#### Forwarding silent pushes on iOS

For [background delivery](https://developer.apple.com/documentation/usernotifications/pushing-background-updates-to-your-app), enable **Background Modes → Remote notifications** (`remote-notification` in `UIBackgroundModes` in `Info.plist`). Implement the app delegate's `DidReceiveRemoteNotification` overload with the fetch completion handler. Call that handler exactly once on every path, with the result of your work.

In **Cloud Messaging 4.0.1**, handle silent data directly from `userInfo`. For a payload without an alert or notification dictionary, `ToFCMNotification()` returns an empty notification in that version.

In the **next release**, the converter preserves the data. To forward it to `NotificationReceived`, import `Plugin.Firebase.CloudMessaging.Platforms.iOS.Extensions` and use the following inside the callback. Skip payloads with an alert, since an alert with `content-available` can also reach the foreground delegate and raise the event twice. This example only forwards the payload and fetches no new data.

```csharp
try {
    if(userInfo["aps"] is NSDictionary aps &&
        aps["content-available"] is NSNumber available && available.Int32Value == 1 &&
        aps["alert"] is null) {
        CrossFirebaseCloudMessaging.Current.OnNotificationReceived(userInfo.ToFCMNotification());
    }
} finally {
    completionHandler(UIBackgroundFetchResult.NoData);
}
```

## Test with curl

Use the [FCM HTTP v1 API](https://firebase.google.com/docs/reference/fcm/rest/v1/projects.messages) with an OAuth 2.0 access token authorized for your Firebase project.

```sh
curl "https://fcm.googleapis.com/v1/projects/${FIREBASE_PROJECT_ID}/messages:send" \
  --header "Authorization: Bearer ${FCM_ACCESS_TOKEN}" \
  --header 'Content-Type: application/json' \
  --data '{
    "message": {
      "token": "<fcm-registration-token>",
      "notification": {
        "title": "Knock knock",
        "body": "Test notification"
      },
      "data": {
        "is_silent_in_foreground": "false"
      }
    }
  }'
```

For [FID registration](#firebase-installation-id-registration-opt-in) in the next release, replace the `token` field with `"fid": "<registered-installation-id>"`.

#### Extra flags
##### is_silent_in_foreground
Set `"is_silent_in_foreground": "true"` in the `data` payload to suppress presentation by Plugin.Firebase. The plugin still raises `NotificationReceived` before checking the flag.

- **Android** — The plugin skips its local notification even for a data-only message delivered to the service in the background. The flag has no effect on [notification messages that Android displays itself](https://firebase.google.com/docs/cloud-messaging/android/receive-messages#backgrounded).
- **iOS** — The flag suppresses foreground presentation. It does not [forward silent pushes](#forwarding-silent-pushes-on-ios) to the event. See the [next-release changes](#next-release-migration-notes) for local notifications and completion handling.

## Troubleshooting

If you are having trouble receiving push notifications on your device, take a look at this helpful https://github.com/TobiasBuchholz/Plugin.Firebase/issues/145#issuecomment-1455182588 by @andyzukunft. Additionally he has created a dedicated project to simplify the demonstration on how Firebase Cloud Messaging works: https://github.com/andyzukunft/Plugin.Firebase/tree/fcm-demo/sample/Fcm

If you publish for iOS with Native AOT (`PublishAot`), see [iOS NativeAOT (`PublishAot`)](https://github.com/TobiasBuchholz/Plugin.Firebase/blob/development/README.md#ios-nativeaot-publishaot) in the README.

## Next-release migration notes

Apps can opt into Firebase Installation ID registration using the [FID setup](#firebase-installation-id-registration-opt-in). Projects implementing or mocking `IFirebaseCloudMessaging` need to add `RegisterAsync()`, `UnregisterAsync()`, `RegistrationReceived` and `UnregistrationReceived`.

On iOS, `GetTokenAsync()` now awaits the native token fetch. Previously it only read the cached token and threw when there was none. See [Registration tokens](#registration-tokens-default) for how it behaves before the APNs token is set.

- Once the APNs token is set, the native SDK can fetch the token from the backend again even when one is cached. This needs a network connection, so the call can fail offline where it previously returned the cached token.
- Failures now fault the returned task instead of being thrown by the call itself, so await the task inside your `try` block. The native fetch completes on the main thread, so blocking on the task there (`.Result`, `.Wait()`) hangs.

On Android, Cloud Messaging now references `Xamarin.Firebase.Messaging` 125.1.0, and Core references `Xamarin.Firebase.Common` 122.1.0. These raise the transitive AndroidX and Kotlin versions for every package that depends on Core, not only Cloud Messaging. Apps that reference AndroidX packages such as Activity, Fragment, Collection or Lifecycle directly may get NU1605 package downgrade errors until they raise those versions to at least the ones NuGet resolves transitively.

On iOS, the `willPresentNotification` and `didReceiveNotificationResponse` delegates now call their completion handler exactly once on every path, as Apple requires:

- A foreground notification with `is_silent_in_foreground` set to `true` completes with `UNNotificationPresentationOptions.None`. Previously the completion handler was never called. The notification is still not shown.
- The presentation options are chosen after the `NotificationReceived` subscribers return, so a subscriber can set `is_silent_in_foreground` in `e.Notification.Data` to suppress the banner. Android already read the flag after its subscribers.
- A local notification with `is_silent_in_foreground` set to `true` in its user info is no longer shown while the app is in the foreground. Previously the flag was ignored on local notifications. If you [forward a silent push](#forwarding-silent-pushes-on-ios) and copy `e.Notification.Data` into a local notification, remove the flag from the copy.
- If a `NotificationReceived` subscriber throws, or the notification can't be converted, iOS now completes with `Banner`, `List` and `Sound`, so the notification is shown unless it was marked silent before the throw. Previously the completion handler was skipped and nothing was shown. Android still skips its local notification when a subscriber throws.
- If a `NotificationTapped` subscriber throws, `didReceiveNotificationResponse` now still completes.
- In both delegates the exception still propagates out of the delegate method into the native caller, as before, so it remains unhandled in your app. Catch exceptions in your subscribers.

On iOS, `NotificationTapped` and `NotificationReceived` deliver more of the payload:

- A tap that arrives before the first `NotificationTapped` subscriber, such as the tap that cold-starts the app, keeps its action identifier when it is raised for that subscriber. Previously only an immediate tap had it. On this path too, it overwrites a sender-supplied `ActionIdentifier` data key.
- A payload with neither an `aps.alert` nor a `notification` dictionary (for example a local notification) now converts with `Data` holding its user info entries. `Body` and `Title` come from `Data["body"]` and `Data["title"]` when present, as on Android. If that leaves either one missing or empty, it comes from the request's displayed `UNNotificationContent.Body` or `Title`, so a local notification raised to `NotificationReceived` or `NotificationTapped` carries the title and body it shows. A payload with an `aps.alert` or `notification` dictionary never uses the displayed values; a field missing from that dictionary still comes from `Data["body"]` or `Data["title"]`. A `notification` dictionary is now also read when the payload has an `aps` dictionary without `alert`. Previously `Data` was `null` and `Body` and `Title` were empty, even for a local notification with a displayed title and body: the custom keys were dropped, an immediate tap threw a `NullReferenceException`, and a `NotificationReceived` subscriber couldn't mark such a notification `is_silent_in_foreground`.
- A payload whose `aps.alert` is a plain string now has its `ImageUrl` read from `fcm_options.image`, as a payload with a dictionary alert already did. Without an image, `ImageUrl` is now `null` instead of an empty string, as for other payloads and on Android. Previously `ImageUrl` was always an empty string for a string alert (#789).

On iOS and Android, a kept `NotificationTapped` tap, such as the tap that cold-starts the app, is now raised at most once:

- If the first subscriber throws while the kept tap is replayed to it, the tap is no longer kept. Subscribers added later don't receive it. Previously it stayed kept and was raised again to every subscriber, including the one that threw, each time another subscriber was added.
- As before, the exception propagates out of `+=` and the throwing handler stays subscribed.
- A tap that arrives on one thread while the first subscriber is being added on another is now raised to that subscriber. Previously it could stay kept, so an app that subscribes once at startup never received it (#787).

On Android, `FirebaseCloudMessagingImplementation.OnNewIntent(intent)` now raises `NotificationTapped` once for a notification tap it is given more than once:

- An intent from a remote notification, which carries `google.message_id`, was raised again each time it was passed to `OnNewIntent`, for example from `MainActivity.OnCreate` after the activity was recreated. The plugin now remembers the message IDs it has raised a tap for while the process runs, and skips an intent with one of them. The intent's extras are not changed (#804). An intent that also carries a local notification still raises that notification's tap.
- The tap counts as handled before the subscribers run. If a subscriber throws, handling the same intent again no longer raises the tap a second time.
- Message IDs are not kept after the process ends. If Android then restores the activity, it passes the original intent to `OnCreate` again. Update your `MainActivity.OnCreate(...)` to call `OnNewIntent` only when `savedInstanceState` is `null`, as shown in the [Android setup](#android-specifics), so an old tap isn't raised again.
- A tap can still be raised again when the user reopens the app from Recents after its activity was finished and its process ended, because Android then starts a new activity with the original intent and no saved state. A local notification's tap can be raised again this way even while the process is still running. Keep your own duplicate check if your app must not handle a tap again in these cases.

## Release notes
- Version 4.0.1
  - Add iOS action identifier to notification body (PR #547)
- Version 4.0.0
  - Upgrade baseline to **.NET 9+**.
- Version 3.1.2
  - Using AdamE.Firebase.iOS.* minimum version 11
- Version 3.1.1
  - Fix/iOS notifications not playing sound (PR #352)
- Version 3.1.0
  - Update to .net8
- Version 3.0.0
  - Swapped Xamarin.Firebase.iOS.CloudMessaging (native SDK 8.10.0) for AdamE.Firebase.iOS.CloudMessaging (native SDK 10.24.0)
- Version 2.0.4
  - Add FirebaseCloudMessagingImplementation.ShowLocalNotificationAction (issue #163)
- Version 2.0.3
  - Enable silent push notifications when the app is in foreground (PR #188)
- Version 2.0.2
  - Prevent error message when no image is attached to push notifications
- Version 2.0.1
  - Remove unnecessary UseMaui property from csproj files
  - Readd net6.0 tfm
