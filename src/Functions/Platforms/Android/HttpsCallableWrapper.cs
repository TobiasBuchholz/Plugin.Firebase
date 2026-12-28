#nullable enable

using System.Collections;
using Android.Gms.Extensions;
using Firebase.Functions;
using Plugin.Firebase.Core.Platforms.Android;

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

    private static object? ToManaged(object? value)
    {
        if(JavaPrimitive.TryRead(value, out var primitive)) {
            return CallableResult.FromPrimitive(primitive);
        }

        switch(value) {
            case null:
                return null;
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