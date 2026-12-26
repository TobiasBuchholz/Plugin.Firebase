namespace Plugin.Firebase.Firestore.Internal;

/// <summary>
/// Converts dictionary keys to the field names of a Firestore map.
/// </summary>
internal static class FirestoreMapKey
{
    /// <summary>
    /// Returns the field name for <paramref name="key"/>.
    /// </summary>
    /// <param name="key">The dictionary key about to be written as a field name.</param>
    /// <exception cref="ArgumentException"><paramref name="key"/> is a <see cref="FieldPath"/> or has no text.</exception>
    public static string ToFieldName(object key)
    {
        ThrowIfFieldPath(key);
        return key.ToString() ?? throw new ArgumentException("Dictionary contains a null key.", nameof(key));
    }

    /// <summary>
    /// Throws when <paramref name="key"/> is a <see cref="FieldPath"/>. Its text is only the type name, so writing it as
    /// a field name would store the value under the wrong field.
    /// </summary>
    /// <param name="key">The dictionary key to check.</param>
    /// <exception cref="ArgumentException"><paramref name="key"/> is a <see cref="FieldPath"/>.</exception>
    public static void ThrowIfFieldPath(object key)
    {
        if(key is FieldPath) {
            throw new ArgumentException(
                "Firestore can't use a FieldPath as a map key. FieldPath keys only work as top-level keys of an update. "
                + "Use string keys and nest dictionaries to write a map instead.",
                nameof(key));
        }
    }
}