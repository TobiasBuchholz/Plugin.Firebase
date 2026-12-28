#nullable enable

using System.Collections;
using Android.Gms.Extensions;
using Firebase.Functions;

namespace Plugin.Firebase.Functions.Platforms.Android;

/// <summary>
/// Android implementation of <see cref="IHttpsCallable"/>.
/// </summary>
public sealed class HttpsCallableWrapper : IHttpsCallable
{
    private readonly HttpsCallableReference _httpsCallable;

    /// <summary>
    /// Wraps a native Android callable reference.
    /// </summary>
    public HttpsCallableWrapper(HttpsCallableReference httpsCallable)
    {
        _httpsCallable = httpsCallable;
    }

    /// <inheritdoc/>
    public async Task<object?> CallAsync(object? data = null)
    {
        var result = await _httpsCallable.Call(CallableRequest.ToNative(data)).AsAsync<HttpsCallableResult>();
        return ToManaged(result.Data);
    }

    // Android collection bindings can unbox Java primitives into CLR values during enumeration.
    private static object? ToManaged(object? value)
    {
        switch(value) {
            case null or string or bool or long or double:
                return value;
            case int integer:
                return (long) integer;
            case float fraction:
                return (double) fraction;
            case Java.Lang.String text:
                return text.ToString();
            case Java.Lang.Boolean flag:
                return flag.BooleanValue();
            case Java.Lang.Double or Java.Lang.Float:
                return ((Java.Lang.Number) value).DoubleValue();
            case Java.Lang.Number number:
                return number.LongValue();
            case IDictionary map:
                var dictionary = new Dictionary<string, object?>();
                foreach(DictionaryEntry pair in map) {
                    dictionary.Add(pair.Key.ToString()!, ToManaged(pair.Value));
                }
                return dictionary;
            case IList array:
                var list = new List<object?>(array.Count);
                foreach(var item in array) {
                    list.Add(ToManaged(item));
                }
                return list;
            default:
                throw new InvalidOperationException($"Unexpected callable result of type {value.GetType()}.");
        }
    }
}