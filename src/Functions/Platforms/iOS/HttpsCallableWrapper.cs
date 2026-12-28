#nullable enable

using Firebase.CloudFunctions;
using ObjCRuntime;

namespace Plugin.Firebase.Functions.Platforms.iOS;

/// <summary>
/// iOS implementation of <see cref="IHttpsCallable"/> that wraps the native <see cref="HttpsCallable"/> type.
/// </summary>
public sealed class HttpsCallableWrapper : IHttpsCallable
{
    // CFBoolean singletons can have the same ObjCType as signed bytes.
    private static readonly NativeHandle BooleanTrue = NSNumber.FromBoolean(true).Handle;
    private static readonly NativeHandle BooleanFalse = NSNumber.FromBoolean(false).Handle;

    private readonly HttpsCallable _httpsCallable;

    /// <summary>
    /// Initializes a new instance of the <see cref="HttpsCallableWrapper"/> class.
    /// </summary>
    /// <param name="httpsCallable">The native iOS HTTPS callable to wrap.</param>
    public HttpsCallableWrapper(HttpsCallable httpsCallable)
    {
        _httpsCallable = httpsCallable;
    }

    /// <inheritdoc/>
    public async Task<object?> CallAsync(object? data = null)
    {
        var result = data is null
            ? await _httpsCallable.CallAsync()
            : await _httpsCallable.CallAsync(CallableRequest.ToNative(data));
        return ToManaged(result.Data);
    }

    private static object? ToManaged(NSObject? value)
    {
        switch(value) {
            case null or NSNull:
                return null;
            case NSString text:
                return text.ToString();
            case NSNumber number:
                if(number.Handle == BooleanTrue || number.Handle == BooleanFalse) {
                    return number.BoolValue;
                }
                if(number.ObjCType is "f" or "d") {
                    return number.DoubleValue;
                }
                if(number.ObjCType is "Q" or "L" && number.UInt64Value > long.MaxValue) {
                    return number.DoubleValue;
                }
                return number.Int64Value;
            case NSDictionary map:
                var dictionary = new Dictionary<string, object?>();
                foreach(var pair in map) {
                    dictionary.Add(((NSString) pair.Key).ToString(), ToManaged(pair.Value));
                }
                return dictionary;
            case NSArray array:
                var list = new List<object?>();
                for(nuint i = 0; i < array.Count; i++) {
                    list.Add(ToManaged(array.GetItem<NSObject>(i)));
                }
                return list;
            default:
                throw new InvalidOperationException($"Unexpected callable result of type {value.GetType()}.");
        }
    }
}