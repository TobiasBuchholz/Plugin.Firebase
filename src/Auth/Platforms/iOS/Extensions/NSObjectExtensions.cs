using Plugin.Firebase.Auth.Internal;
using Plugin.Firebase.Core.Platforms.iOS;
using Plugin.Firebase.Core.Platforms.iOS.Extensions;

namespace Plugin.Firebase.Auth.Platforms.iOS.Extensions;

/// <summary>
/// Provides extension methods for converting native iOS NSObject types to .NET objects.
/// </summary>
public static class NSObjectExtensions
{
    /// <summary>
    /// Converts an NSObject to a .NET object of the specified target type.
    /// </summary>
    /// <param name="this">The NSObject to convert.</param>
    /// <param name="targetType">The optional target type for the conversion.</param>
    /// <returns>The converted .NET object, or null for NSNull values.</returns>
    /// <exception cref="ArgumentException">Thrown when the NSObject type is not supported for conversion.</exception>
    /// <exception cref="OverflowException">Thrown when a number doesn't fit the numeric or enum target type.</exception>
    /// <exception cref="InvalidCastException">
    /// Thrown when a string, number or boolean is read as a type that doesn't match it, for example a string or boolean
    /// as a number or a number as <see cref="string"/>, when any value is read as <see cref="char"/>, or when an array
    /// or object is read as a type that isn't a list or dictionary.
    /// </exception>
    public static object? ToObject(this NSObject @this, Type? targetType = null)
    {
        switch(@this) {
            case NSNumber x:
                return x.ToObject(targetType);
            case NSString x:
                return ClaimValueConverter.ToRequestedType(x.ToString(), targetType);
            case NSDate x:
                return x.ToDateTimeOffset();
            case NSDictionary x:
                return ClaimValueConverter.ToRequestedDictionary(x.ToDictionaryObject(targetType), targetType);
            case NSArray x:
                return x.ToList(ClaimValueConverter.GetListElementType(targetType));
            case NSNull:
                return null;
            default:
                throw new ArgumentException(
                    $"Could not convert NSObject of type {@this.GetType()} to object"
                );
        }
    }

    /// <summary>
    /// Converts an NSNumber to a .NET object of the specified target type.
    /// </summary>
    /// <remarks>
    /// A boolean NSNumber (a CFBoolean, which is what JSON <c>true</c> and <c>false</c> parse to) converts to
    /// <see cref="bool"/> and is never read as a number. Any other NSNumber converts to a numeric or enum target
    /// without wrapping: fractional values truncate toward zero, and values that don't fit throw
    /// <see cref="OverflowException"/>. A number read as a type it doesn't match, such as <see cref="string"/> or
    /// <see cref="bool"/>, throws <see cref="InvalidCastException"/>.
    /// </remarks>
    /// <param name="this">The NSNumber to convert.</param>
    /// <param name="targetType">The optional target type for the conversion. Without one the number keeps its natural .NET type.</param>
    /// <returns>The converted .NET value.</returns>
    /// <exception cref="OverflowException">
    /// The value doesn't fit the numeric or enum target, or it is NaN or infinite and the target is integral, an enum
    /// or <see cref="decimal"/>.
    /// </exception>
    /// <exception cref="InvalidCastException">
    /// The NSNumber is read as a type it doesn't match: a boolean as a number or string, a number as a type such as
    /// <see cref="string"/> or <see cref="bool"/>, or either as <see cref="char"/>.
    /// </exception>
    public static object? ToObject(this NSNumber @this, Type? targetType = null)
    {
        // A rounded double can put an out-of-range claim back in range. Keep the exact
        // digits for ClaimValueConverter, including when the caller requests a double.
        if(@this is NSDecimalNumber number) {
            return ClaimValueConverter.ToRequestedType(new ClaimValueConverter.DecimalText(number.StringValue), targetType);
        }

        var value = NativeNumber.Read(@this);
        if(targetType == null || targetType == typeof(object)) {
            return value;
        }

        // Typed claims use a wide source for range checks.
        object source = value switch {
            sbyte or short or int => Convert.ToInt64(value),
            byte or ushort or uint => Convert.ToUInt64(value),
            float single => (double) single,
            _ => value
        };
        return ClaimValueConverter.ToRequestedType(source, targetType);
    }
}