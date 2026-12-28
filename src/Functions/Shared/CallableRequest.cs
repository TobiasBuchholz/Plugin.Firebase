#if ANDROID || IOS
#nullable enable

using System.Collections;
#if ANDROID
using NativeString = Java.Lang.String;
using NativeObject = Java.Lang.Object;
using NativeMap = Android.Runtime.JavaDictionary;
using NativeList = Android.Runtime.JavaList;
#else
using NativeString = Foundation.NSString;
using NativeObject = Foundation.NSObject;
using NativeMap = Foundation.NSMutableDictionary;
using NativeList = Foundation.NSMutableArray;
#endif

namespace Plugin.Firebase.Functions;

internal static class CallableRequest
{
    internal static NativeObject? ToNative(object? data)
    {
        return ConvertValue(data, new HashSet<object>(ReferenceEqualityComparer.Instance));
    }

#if IOS
    // Foundation collections use NSNull for null entries.
    [return: System.Diagnostics.CodeAnalysis.NotNull]
#endif
    private static NativeObject? ConvertValue(object? value, HashSet<object> ancestors)
    {
        switch(value) {
            case null:
#if ANDROID
                return null;
#else
                return NSNull.Null;
#endif
            case string text:
                return new NativeString(text);
            case bool flag:
                return Box(flag);
            case sbyte or byte or short or ushort or int or uint or long or ulong and <= long.MaxValue:
                return Box(Convert.ToInt64(value));
            case float single when float.IsFinite(single):
                return Box((double) single);
            case double number when double.IsFinite(number):
                return Box(number);
            case Array { Rank: > 1 }:
                throw new ArgumentException("Callable arrays must be one-dimensional.");
            case IDictionary<string, object?> or IDictionary or IList<object?> or IList:
                if(!ancestors.Add(value)) {
                    throw new ArgumentException("Callable data contains a circular reference.");
                }
                var result = ConvertCollection(value, ancestors);
                ancestors.Remove(value);
                return result;
            default:
                throw new ArgumentException($"Unsupported callable value of type {value.GetType()}.");
        }
    }

#if ANDROID
    private static NativeObject Box(bool value) => Java.Lang.Boolean.ValueOf(value);
    private static NativeObject Box(long value) => Java.Lang.Long.ValueOf(value);
    private static NativeObject Box(double value) => Java.Lang.Double.ValueOf(value);
#else
    private static NativeObject Box(bool value) => NSNumber.FromBoolean(value);
    private static NativeObject Box(long value) => NSNumber.FromInt64(value);
    private static NativeObject Box(double value) => NSNumber.FromDouble(value);
#endif

    private static NativeObject ConvertCollection(object value, HashSet<object> ancestors)
    {
        if(value is IDictionary<string, object?> dictionary) {
            var map = new NativeMap();
            foreach(var (key, item) in dictionary) {
                map.Add(new NativeString(key), ConvertValue(item, ancestors));
            }
            return map;
        }

        if(value is IDictionary entries) {
            var map = new NativeMap();
            foreach(DictionaryEntry entry in entries) {
                if(entry.Key is not string key) {
                    throw new ArgumentException("Callable dictionary keys must be strings.");
                }
                map.Add(new NativeString(key), ConvertValue(entry.Value, ancestors));
            }
            return map;
        }

        var list = new NativeList();
        foreach(var item in (IEnumerable) value) {
            list.Add(ConvertValue(item, ancestors));
        }
        return list;
    }
}
#endif