namespace Plugin.Firebase.Auth;

/// <summary>
/// A data class containing the ID token JWT string and other properties associated with the token including the decoded payload claims.
/// </summary>
public interface IAuthTokenResult
{
    /// <summary>
    /// Retrieves the claim converted to the generic type parameter. Nested JSON objects are returned as dictionaries, and
    /// nested JSON arrays are returned as lists.
    /// </summary>
    /// <remarks>
    /// <para>
    /// A numeric claim can be read as any numeric type (<see cref="sbyte"/> through <see cref="ulong"/>,
    /// <see cref="float"/>, <see cref="double"/> and <see cref="decimal"/>), as an enum, or as a nullable form of
    /// either.
    /// </para>
    /// <list type="bullet">
    /// <item><description>
    /// A fractional value read as an integral type or an enum truncates toward zero: 2.7 becomes 2 and -2.7 becomes -2.
    /// The range check uses the value before truncation, so 2147483647.9 read as <see cref="int"/> or -0.5 read as
    /// <see cref="uint"/> throws <see cref="OverflowException"/>.
    /// </description></item>
    /// <item><description>
    /// A value outside the range of the requested type throws <see cref="OverflowException"/> instead of wrapping. An
    /// enum is range checked against its underlying type, not against its defined members.
    /// </description></item>
    /// <item><description>
    /// NaN and infinity throw <see cref="OverflowException"/> when read as an integral type, an enum or
    /// <see cref="decimal"/>. A value that would round to infinity when read as <see cref="float"/> throws
    /// <see cref="OverflowException"/>.
    /// </description></item>
    /// <item><description>
    /// Claims are not coerced between JSON types. Reading a string or boolean claim as a numeric type or an enum, a
    /// numeric or boolean claim as a <see cref="string"/>, a numeric claim as a <see cref="bool"/>, or any claim as
    /// <see cref="char"/> throws <see cref="InvalidCastException"/>. So does reading an array or object claim as a
    /// type that isn't a list or dictionary.
    /// </description></item>
    /// </list>
    /// <para>
    /// The elements of a requested list type and the values of a requested dictionary type follow the same rules, so a
    /// numeric value, or a nested object, in a dictionary read with <see cref="string"/> values throws
    /// <see cref="InvalidCastException"/>.
    /// </para>
    /// <para>
    /// A JSON <c>null</c> inside an array or object claim is kept as <c>null</c> when the requested element or value
    /// type can hold it, such as <c>List&lt;long?&gt;</c> or <c>Dictionary&lt;string, string&gt;</c>. Read into a
    /// non-nullable value type, such as <c>List&lt;long&gt;</c>, it throws <see cref="ArgumentNullException"/>.
    /// </para>
    /// <para>
    /// Numbers are converted, and range checked, from the value the native JSON parser stores. Digits the parser has
    /// already rounded away can't be recovered. On iOS, the parser stores some numbers that don't fit a 64-bit integer
    /// or a <see cref="double"/>, such as integers outside the 64-bit range, as a decimal number with more digits, and
    /// those stored digits are used. Android parses such numbers as <see cref="double"/>, so there they keep only
    /// <see cref="double"/> precision and can convert differently.
    /// </para>
    /// <para>
    /// A JSON <c>null</c> claim read as a non-nullable value type throws; currently that is a
    /// <see cref="NullReferenceException"/>.
    /// </para>
    /// <para>
    /// Collection elements or values requested as <see cref="object"/> preserve the platform-specific
    /// integer types described on <see cref="Claims"/>. Use a typed collection for consistent numeric types.
    /// </para>
    /// </remarks>
    /// <param name="key">Key of the claim</param>
    /// <typeparam name="T">Type of the claim</typeparam>
    /// <returns>The claim value converted to <typeparamref name="T"/>.</returns>
    /// <exception cref="KeyNotFoundException">
    /// The token has no claim named <paramref name="key"/>.
    /// </exception>
    /// <exception cref="OverflowException">
    /// The claim is numeric and its value doesn't fit <typeparamref name="T"/>.
    /// </exception>
    /// <exception cref="ArgumentNullException">
    /// The claim is an array or object that holds a JSON <c>null</c>, and the element or value type of
    /// <typeparamref name="T"/> is a non-nullable value type.
    /// </exception>
    /// <exception cref="InvalidCastException">
    /// The claim's JSON type doesn't match <typeparamref name="T"/>.
    /// </exception>
    T GetClaim<T>(string key);

    /// <summary>
    /// Stores the ID token’s authentication date. This is the date the user was signed in and NOT the date the token was refreshed.
    /// </summary>
    DateTimeOffset AuthDate { get; }

    /// <summary>
    /// Stores the entire payload of claims found on the ID token. This includes the standard reserved claims as well as custom claims
    /// set by the developer via the Admin SDK. Nested JSON objects are represented as dictionaries, and nested JSON arrays are represented
    /// as lists.
    /// </summary>
    /// <remarks>
    /// Android boxes integers in the signed 32-bit range as <see cref="int"/> and larger signed integers
    /// as <see cref="long"/>. iOS typically uses <see cref="long"/> for both. For signed 64-bit values,
    /// use <c>GetClaim&lt;long&gt;</c> or <c>Convert.ToInt64</c> instead of casting the boxed value.
    /// </remarks>
    IDictionary<string, object> Claims { get; }

    /// <summary>
    /// Stores the ID token’s expiration date.
    /// </summary>
    DateTimeOffset ExpirationDate { get; }

    /// <summary>
    /// Stores the date that the ID token was issued. This is the date last refreshed and NOT the last authentication date.
    /// </summary>
    DateTimeOffset IssuedAtDate { get; }

    /// <summary>
    /// Stores sign-in provider through which the token was obtained. This does not necessarily map to provider IDs.
    /// </summary>
    string? SignInProvider { get; }

    /// <summary>
    /// Stores sign-in second factor through which the token was obtained.
    /// </summary>
    string? SignInSecondFactor { get; }

    /// <summary>
    /// Stores the JWT string of the ID token.
    /// </summary>
    string? Token { get; }
}