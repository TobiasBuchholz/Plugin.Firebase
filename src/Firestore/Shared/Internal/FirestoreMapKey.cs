namespace Plugin.Firebase.Firestore.Internal;

/// <summary>
/// Converts dictionary keys to the field names of a Firestore map.
/// </summary>
internal static class FirestoreMapKey
{
    /// <summary>
    /// Returns <paramref name="key"/> as a field name. The native SDKs only take strings.
    /// </summary>
    /// <param name="key">The dictionary key about to be written as a field name.</param>
    /// <exception cref="ArgumentException"><paramref name="key"/> isn't a string.</exception>
    public static string ToFieldName(object? key)
    {
        return key as string ?? throw new ArgumentException(
            $"Firestore field names are strings, so a key of type {key?.GetType().ToString() ?? "null"} can't be used. "
            + "Use a string key. FieldPath keys only work as top-level keys of an update.",
            nameof(key));
    }
}