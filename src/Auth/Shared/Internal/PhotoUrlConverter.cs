namespace Plugin.Firebase.Auth.Internal;

/// <summary>
/// Converts the text of a native photo URL to a <see cref="Uri"/>, with the same rules on both platforms.
/// </summary>
internal static class PhotoUrlConverter
{
    /// <summary>
    /// Returns a relative <see cref="Uri"/> for a relative value, and null for a value <see cref="Uri"/> can't parse,
    /// such as <c>http://host:port</c>. Never throws, so that reading a user doesn't fail on what the account stores.
    /// </summary>
    public static Uri? ToUri(string? value)
    {
        return Uri.TryCreate(value, UriKind.RelativeOrAbsolute, out var uri) ? uri : null;
    }
}
