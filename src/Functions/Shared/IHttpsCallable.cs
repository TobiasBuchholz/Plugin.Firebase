#nullable enable

namespace Plugin.Firebase.Functions;

/// <summary>
/// A reference to a particular callable HTTPS trigger in Cloud Functions.
/// </summary>
public interface IHttpsCallable
{
    /// <summary>
    /// Calls the function with a value. Strings pass through unchanged in both directions, including JSON text.
    /// </summary>
    /// <param name="data">
    /// A string, boolean, integer (sbyte through ulong within the signed 64-bit range), finite float or double,
    /// null, or a string-keyed dictionary, list or array of these values. Omitting data sends null.
    /// </param>
    /// <returns>
    /// The function result as a <see cref="string"/>, <see cref="bool"/>, <see cref="long"/>,
    /// <see cref="double"/>, <see langword="null"/>, <c>IDictionary&lt;string, object?&gt;</c> or
    /// <c>IList&lt;object?&gt;</c>. The same mapping applies to nested values. Numeric types reflect the
    /// native result and can change in transit. Use strings for identifiers that must stay exact.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// The request contains an unsupported value, a non-string key or a circular reference.
    /// </exception>
    /// <exception cref="OverflowException">
    /// On iOS, the result contains an unsigned integer greater than <see cref="long.MaxValue"/>.
    /// The Android SDK rejects such wrapped integers during decoding.
    /// </exception>
    Task<object?> CallAsync(object? data = null);
}