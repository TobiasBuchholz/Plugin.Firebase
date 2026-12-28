namespace Playground.Common.Services.PushNotification;

internal static class PushNotification
{
    public static Dictionary<string, object> FromTokens(IEnumerable<string> fcmTokens, string title, string body)
    {
        return new Dictionary<string, object> {
            ["type"] = nameof(PushNotificationType.TOKENS),
            ["title"] = title,
            ["body"] = body,
            ["fcm_tokens"] = fcmTokens.ToArray(),
            ["topic"] = null
        };
    }

    public static Dictionary<string, object> FromTopic(string topic, string title, string body)
    {
        return new Dictionary<string, object> {
            ["type"] = nameof(PushNotificationType.TOPIC),
            ["title"] = title,
            ["body"] = body,
            ["fcm_tokens"] = null,
            ["topic"] = topic
        };
    }
}