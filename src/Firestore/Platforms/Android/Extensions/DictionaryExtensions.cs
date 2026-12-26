using System.Collections;
using System.Text.Json;
using System.Text.Json.Nodes;
using Java.Util;
using IMap = Java.Util.IMap;
using IList = System.Collections.IList;
using NativeFieldPath = Firebase.Firestore.FieldPath;
using NativeFieldValue = Firebase.Firestore.FieldValue;
using NativeGeoPoint = Firebase.Firestore.GeoPoint;

namespace Plugin.Firebase.Firestore.Platforms.Android.Extensions;

public static class DictionaryExtensions
{
    public static HashMap ToHashMap(this IDictionary<object, object?> dictionary)
    {
        var map = new HashMap();
        dictionary.ToList().ForEach(x => map.Put(x.Key, x.Value));
        return map;
    }

    public static HashMap ToHashMap(this IDictionary<string, object?> dictionary)
    {
        var hashMap = new HashMap();
        dictionary.ToList().ForEach(x => {
            if(x.Value is JsonObject jsonValue) {
                var deserialized = jsonValue.Deserialize<Dictionary<string, object?>>();
                hashMap.Put(x.Key, (deserialized ?? new Dictionary<string, object?>()).ToHashMap());
            } else {
                hashMap.Put(x.Key, x.Value);
            }
        });
        return hashMap;
    }

    internal static HashMap ToHashMap(this IEnumerable<(object, object?)> tuples)
    {
        var dict = new Dictionary<object, object?>();
        tuples.ToList().ForEach(x => dict.Add(x.Item1, x.Item2));
        return dict.ToHashMap();
    }

    private static void Put(this IMap @this, object key, object? value)
    {
        // numbers and enums go through the same conversion as ToJavaObject, so set and update writes agree
        if(JavaObjectExtensions.TryToJavaNumber(value, out var number)) {
            @this.Put(key.ToString(), number);
            return;
        }

        switch(value) {
            case bool x:
                @this.Put(key.ToString(), x);
                break;
            case string x:
                @this.Put(key.ToString(), x);
                break;
            case IList x:
                @this.Put(key.ToString(), x.ToJavaList());
                break;
            case DateTime x:
                @this.Put(key.ToString(), x.ToTimestamp());
                break;
            case DateTimeOffset x:
                @this.Put(key.ToString(), x.ToTimestamp());
                break;
            case IFirestoreObject x:
                @this.Put(key.ToString(), x.ToJavaObject());
                break;
            case IDictionary x:
                @this.Put(key.ToString(), x.ToHashMapFromNonGenericDict());
                break;
            case FieldValue x:
                @this.Put(key.ToString(), x.ToNative());
                break;
            case IDocumentReference x:
                @this.Put(key.ToString(), x.ToJavaObject());
                break;
            case GeoPoint x:
                @this.Put(key.ToString(), new NativeGeoPoint(x.Latitude, x.Longitude));
                break;
            default:
                if(value == null) {
                    @this.Put(key.ToString(), null);
                    break;
                } else {
                    throw new ArgumentException($"Couldn't put object of type {value.GetType()} into {nameof(HashMap)}");
                }
        }
    }

    public static HashMap ToHashMapFromNonGenericDict(this IDictionary dictionary)
    {
        var hashMap = new HashMap();
        foreach(DictionaryEntry entry in dictionary) {
            hashMap.Put(entry.Key, entry.Value);
        }
        return hashMap;
    }

    public static HashMap ToHashMap(this object @this)
    {
        switch(@this) {
            case IDictionary<string, object?> stringDictionary:
                return stringDictionary.ToHashMap();
            case IDictionary<object, object?> objectDictionary:
                return objectDictionary.ToHashMap();
            case IDictionary dictionary:
                return dictionary.ToHashMapFromNonGenericDict();
        }

        var map = new HashMap();
        var properties = @this.GetType().GetProperties();
        foreach(var property in properties) {
            var attributes = property.GetCustomAttributes(typeof(FirestorePropertyAttribute), true);
            if(attributes.Any()) {
                var attribute = (FirestorePropertyAttribute) attributes[0];
                map.Put(attribute.PropertyName, property.GetValue(@this));
            }

            var timestampAttributes = property.GetCustomAttributes(typeof(FirestoreServerTimestampAttribute), true);
            if(timestampAttributes.Any()) {
                var attribute = (FirestoreServerTimestampAttribute) timestampAttributes[0];
                map.Put(attribute.PropertyName, NativeFieldValue.ServerTimestamp());
            }
        }
        return map;
    }

    public static IDictionary<string, Java.Lang.Object?> ToJavaObjectDictionary(this IEnumerable<(string, object?)> tuples)
    {
        var dict = new Dictionary<string, object?>();
        tuples.ToList().ForEach(x => dict.Add(x.Item1, x.Item2));
        return dict.ToJavaObjectDictionary();
    }

    public static IDictionary<string, Java.Lang.Object?> ToJavaObjectDictionary(this IDictionary<string, object?> dictionary)
    {
        var result = new Dictionary<string, Java.Lang.Object?>();
        dictionary.ToList().ForEach(x => result.Add(x.Key, x.Value.ToJavaObject()));
        return result;
    }

    public static IDictionary<string, Java.Lang.Object?> ToJavaObjectDictionary(this IDictionary<object, object?> @this)
    {
        var dict = new Dictionary<string, object?>();
        @this.ToList().ForEach(x => dict.Add(x.Key.ToString() ?? throw new ArgumentException("Dictionary contains a null key."), x.Value));
        return dict.ToJavaObjectDictionary();
    }

    /// <summary>
    /// Converts a dictionary with at least one <see cref="FieldPath"/> key to the arguments of the native
    /// <c>update(FieldPath, Object, Object...)</c> overloads, because <c>update(Map)</c> only takes string keys.
    /// Returns null if there is no such key.
    /// </summary>
    internal static (NativeFieldPath FieldPath, Java.Lang.Object? Value, Java.Lang.Object?[] MoreFieldsAndValues)? ToFieldPathUpdate(
        this IDictionary<object, object?> @this)
    {
        var first = @this.FirstOrDefault(x => x.Key is FieldPath);
        if(first.Key is not FieldPath firstFieldPath) {
            return null;
        }

        // the remaining fields may be a FieldPath or a string, which the native SDK splits on dots like update(Map)
        var moreFieldsAndValues = new List<Java.Lang.Object?>();
        foreach(var (key, value) in @this) {
            if(ReferenceEquals(key, firstFieldPath)) {
                continue;
            }
            moreFieldsAndValues.Add(key is FieldPath fieldPath ? fieldPath.ToNative() : key.ToString());
            moreFieldsAndValues.Add(value.ToJavaObject());
        }
        return (firstFieldPath.ToNative(), first.Value.ToJavaObject(), moreFieldsAndValues.ToArray());
    }
}