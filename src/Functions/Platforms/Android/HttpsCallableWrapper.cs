using System.Text.Json;
using Android.Gms.Extensions;
using Firebase.Functions;
using GoogleGson;
using Java.Lang;

namespace Plugin.Firebase.Functions.Platforms.Android;

public sealed class HttpsCallableWrapper : IHttpsCallable
{
    // strict like NSJSONSerialization on iOS - Gson's default lenient mode would send malformed
    // input such as abc123, True, NaN or 'x' as a value instead of rejecting it
    private static readonly Gson RequestGson = new GsonBuilder().SetStrictness(Strictness.Strict).Create();

    // Gson omits null object properties by default, while NSJSONSerialization on iOS keeps them
    private static readonly Gson ResponseGson = new GsonBuilder().SerializeNulls().Create();

    private readonly HttpsCallableReference _httpsCallable;

    public HttpsCallableWrapper(HttpsCallableReference httpsCallable)
    {
        _httpsCallable = httpsCallable;
    }

    public Task CallAsync(string dataJson = null)
    {
        return _httpsCallable.Call(ConvertJsonToData(dataJson)).AsAsync();
    }

    private static Java.Lang.Object ConvertJsonToData(string dataJson = null)
    {
        // the callable protocol accepts any valid JSON value for data - deserialize into
        // plain Java objects instead of forcing a HashMap so arrays and scalars work
        return RequestGson.FromJson(dataJson, Class.FromType(typeof(Java.Lang.Object)));
    }

    public async Task<TResponse> CallAsync<TResponse>(string dataJson = null)
    {
        var result = await _httpsCallable.Call(ConvertJsonToData(dataJson)).AsAsync<HttpsCallableResult>();
        return DeserializeResponse<TResponse>(result.Data);
    }

    private static TResponse DeserializeResponse<TResponse>(Java.Lang.Object data)
    {
        if(data == null) {
            return default;
        }

        if(data is Java.Lang.String stringData) {
            return DeserializeStringResponse<TResponse>(stringData.ToString());
        }

        var json = ConvertDataToJson(data);
        if(json == null) {
            return default;
        }

        if(typeof(TResponse) == typeof(string)) {
            return (TResponse) (object) json;
        }

        return JsonSerializer.Deserialize<TResponse>(json);
    }

    private static TResponse DeserializeStringResponse<TResponse>(string value)
    {
        if(value == null) {
            return default;
        }

        if(typeof(TResponse) == typeof(string)) {
            // Earlier releases decoded JSON string literals and JSON null returned by the callable.
            // Plain native strings still pass through as-is.
            return (TResponse) (object) DecodeStringOrNullLiteral(value);
        }

        var json = IsJson(value)
            ? value
            : JsonSerializer.Serialize(value);
        return JsonSerializer.Deserialize<TResponse>(json);
    }

    private static string DecodeStringOrNullLiteral(string value)
    {
        // JSON allows only these whitespace characters around a value
        if(value.AsSpan().Trim(" \t\r\n".AsSpan()).SequenceEqual("null".AsSpan())) {
            return null;
        }

        if(!value.AsSpan().TrimStart().StartsWith("\"".AsSpan(), StringComparison.Ordinal)) {
            return value;
        }

        try {
            using var json = JsonDocument.Parse(value);
            return json.RootElement.GetString();
        } catch(JsonException) {
            return value;
        }
    }

    private static bool IsJson(string value)
    {
        try {
            using var _ = JsonDocument.Parse(value);
            return true;
        } catch(JsonException) {
            return false;
        }
    }

    private static string ConvertDataToJson(Java.Lang.Object data)
    {
        return data switch {
            null => null,
            _ => ResponseGson.ToJson(data)
        };
    }
}