using System.Collections;
using System.Diagnostics.CodeAnalysis;
using Java.Util;
using Android.Runtime;
using AndroidX.Collection;
using Firebase.Firestore;
using Plugin.Firebase.Firestore.Internal;
using IList = System.Collections.IList;
using NativeFirebase = Firebase;
using System.Diagnostics;

namespace Plugin.Firebase.Firestore.Platforms.Android.Extensions;

public static class JavaObjectExtensions
{
    public static T Cast<T>(this IDictionary<string, Java.Lang.Object> @this, string? documentId = null)
    {
        // without this a target that isn't a model, such as int or List<string>, came back as its default or empty
        FirestoreValueConversion.EnsureDocumentTarget(typeof(T));
        return (T) ((IDictionary) @this).Cast(typeof(T), documentId);
    }

    /// <summary>
    /// Converts a .NET value to the Java object the native Firestore SDK writes. Numbers and enums follow the
    /// write rules shared with iOS: integral values become <see cref="Java.Lang.Long"/> and <see cref="float"/>
    /// and <see cref="double"/> become <see cref="Java.Lang.Double"/>.
    /// </summary>
    /// <exception cref="ArgumentException">
    /// The value has no Firestore representation, for example a <see cref="decimal"/>, a <see cref="char"/> or a
    /// <see cref="ulong"/> above <see cref="long.MaxValue"/>.
    /// </exception>
    public static Java.Lang.Object? ToJavaObject(this object? @this)
    {
        if(TryToJavaNumber(@this, out var number)) {
            return number;
        }

        switch(@this) {
            case null:
                return null;
            case string x:
                return x;
            case bool x:
                return x;
            case Java.Lang.ICharSequence x:
                return x.ToString();
            case DateTime x:
                return x.ToTimestamp();
            case DateTimeOffset x:
                return x.ToTimestamp();
            case FieldValue x:
                return x.ToNative();
            case JavaDictionary x:
                return x;
            case HashMap x:
                return x;
            case IDictionary<string, object?> x:
                return x.ToHashMap();
            case IDictionary<object, object?> x:
                return x.ToHashMap();
            case IDictionary x:
                return x.ToHashMapFromNonGenericDict();
            case IList x:
                return x.ToJavaList();
            case DocumentReferenceWrapper x:
                return x.Wrapped;
            case GeoPoint x:
                return new global::Firebase.Firestore.GeoPoint(x.Latitude, x.Longitude);
            case IFirestoreObject x:
                return x.ToJavaObject();
            default:
                throw new ArgumentException($"Could not convert object of type {@this.GetType()} to Java.Lang.Object. Does it extend {nameof(IFirestoreObject)}?");
        }
    }

    /// <summary>
    /// Converts a number or enum with <see cref="FirestoreNumericWrites"/>. <see cref="DictionaryExtensions"/> uses
    /// this as well, so set and update writes store numbers the same way.
    /// </summary>
    /// <remarks>
    /// Like <see cref="FirestoreNumericWrites.TryWiden"/>, this throws despite its name: false only means that
    /// <paramref name="value"/> isn't a number.
    /// </remarks>
    /// <exception cref="ArgumentException">
    /// <paramref name="value"/> is a number with no Firestore representation, or a <see cref="byte"/> or
    /// <see cref="sbyte"/> array.
    /// </exception>
    internal static bool TryToJavaNumber(object? value, [NotNullWhen(true)] out Java.Lang.Object? number)
    {
        if(!FirestoreNumericWrites.TryWiden(value, out var widened)) {
            number = null;
            return false;
        }

        number = widened is long int64 ? Java.Lang.Long.ValueOf(int64) : Java.Lang.Double.ValueOf((double) widened);
        return true;
    }

    public static Java.Lang.Object ToJavaObject(this IFirestoreObject @this)
    {
        var javaObject = @this.ToHashMap().ToJavaObject();
        if(javaObject is null) {
            throw new InvalidOperationException("Could not convert Firestore object to Java.Lang.Object.");
        }

        return javaObject;
    }

    public static object? ToObject(this Java.Lang.Object? @this, Type? targetType = null)
    {
        return @this.ToObject(targetType, field: null);
    }

    internal static object? ToObject(this Java.Lang.Object? @this, Type? targetType, string? field)
    {
        // the rules are shared with iOS: the value has to match the target type, except that numbers
        // convert between numeric and enum types, so a mismatch throws InvalidCastException
        var value = @this.Unwrap(targetType, field);
        // Like NSDate on iOS, a java.util.Date passed in directly ignores targetType and stays a DateTimeOffset.
        return @this is Date
            ? value
            : FirestoreValueConversion.ToTargetType(value, targetType, field);
    }

    private static object? Unwrap(this Java.Lang.Object? @this, Type? targetType, string? field)
    {
        switch(@this) {
            case null:
                return null;
            case Java.Lang.ICharSequence x:
                return x.ToString();
            case Java.Lang.Boolean x:
                return x.BooleanValue();
            case Java.Lang.Integer x:
                return x.IntValue();
            case Java.Lang.Double x:
                return x.DoubleValue();
            case Java.Lang.Float x:
                return x.FloatValue();
            case Java.Lang.Long x:
                return x.LongValue();
            // Firestore reads return Timestamp, never java.util.Date. The case stays because ToObject is a public
            // extension method, and callers can pass it a Date directly.
            case Date x:
                return x.ToDateTimeOffset();
            case NativeFirebase.Timestamp x:
                // DateTime? targets get a DateTime too: a boxed DateTimeOffset can't be assigned to them.
                if(targetType is not null && (Nullable.GetUnderlyingType(targetType) ?? targetType) == typeof(DateTime))
                    return x.ToDateTime();
                else
                    return x.ToDateTimeOffset();
            case IDictionary x:
                FirestoreValueConversion.EnsureMapTarget(targetType, field);
                return x.ToDictionaryObject(targetType);
            case JavaList x:
                if(targetType is null) {
                    return x.ToList();
                }
                FirestoreValueConversion.EnsureArrayTarget(targetType, field);
                return x.ToList(GetGenericListType(targetType), field);
            case global::Firebase.Firestore.GeoPoint x:
                return new GeoPoint(x.Latitude, x.Longitude);
            case DocumentReference x:
                return new DocumentReferenceWrapper(x);
            case ArrayMap x:
                return x.ToDictionary();
            default:
                throw new ArgumentException($"Could not convert Java.Lang.Object of type {@this.GetType()} to object");
        }
    }

    private static object ToDictionaryObject(this IDictionary @this, Type? targetType)
    {
        if(targetType == null) {
            return @this.ToDictionary();
        } else if(targetType == typeof(object)) {
            return @this.ToDictionary(typeof(string), typeof(object));
        } else if(IsDictionaryType(targetType)) {
            var types = targetType.GenericTypeArguments;
            return @this.ToDictionary(types[0], types[1]);
        } else {
            return @this.Cast(targetType);
        }
    }

    public static IDictionary ToDictionary(this IDictionary @this, Type keyType, Type valueType)
    {
        var dict = Activator.CreateInstance(typeof(Dictionary<,>).MakeGenericType(keyType, valueType)) as IDictionary;
        if(dict is null) {
            throw new InvalidOperationException("Could not create dictionary of type " + valueType);
        }

        foreach(var rawKey in @this.Keys) {
            if(rawKey is null) {
                throw new ArgumentException("Dictionary contains a null key.");
            }

            // a map key is the field name of its value
            var field = rawKey.ToString()!;
            var key = FirestoreValueConversion.ToKeyType(field, keyType);
            dict[key] = ConvertToObject(valueType, @this[rawKey], field);
        }
        return dict;
    }

    private static IDictionary<string, object?> ToDictionary(this IDictionary @this)
    {
        var dict = new Dictionary<string, object?>();
        foreach(var rawKey in @this.Keys) {
            if(rawKey is null) {
                throw new ArgumentException("Dictionary contains a null key.");
            }

            var key = rawKey.ToString();
            if(key is null) {
                throw new ArgumentException("Dictionary contains a null key.");
            }

            dict[key] = ConvertToObject(typeof(object), @this[rawKey]);
        }
        return dict;
    }

    private static object Cast(this IDictionary @this, Type targetType, string? documentId = null)
    {
        // A nullable struct model is created as its underlying type: Activator.CreateInstance returns null for a
        // Nullable<T>. Other nullable targets, such as int?, aren't models and stay as they are, so a document
        // read into one doesn't come back as a default value.
        if(Nullable.GetUnderlyingType(targetType) is { } underlyingType && typeof(IFirestoreObject).IsAssignableFrom(underlyingType)) {
            targetType = underlyingType;
        }
        if(targetType == typeof(object) || IsDictionaryType(targetType)) {
            return @this.ToDictionaryObject(targetType);
        }

        var instance = Activator.CreateInstance(targetType);
        if(instance is null) {
            throw new InvalidOperationException("Could not create instance of type " + targetType);
        }

        var properties = targetType.GetProperties();
        foreach(var property in properties) {
            if(documentId != null && property.GetCustomAttributes(typeof(FirestoreDocumentIdAttribute), true).Any()) {
                property.SetValue(instance, documentId);
                continue;
            }

            var attributes = property.GetCustomAttributes(typeof(FirestorePropertyAttribute), true);
            if(attributes.Any()) {
                var attribute = (FirestorePropertyAttribute) attributes[0];
                if(!@this.Contains(attribute.PropertyName)) {
                    Debug.WriteLine($"[Plugin.Firebase] Couldn't cast property '{attribute.PropertyName}' of '{targetType}' because it's not contained in the dictionary.");
                    continue;
                }

                // values that aren't java peers arrive as CTS-mapped CLR types (e.g. long, double), so they still need
                // to be narrowed to the declared property type; sharing the dictionary path's conversion keeps both identical
                var value = ConvertToObject(property.PropertyType, @this[attribute.PropertyName], attribute.PropertyName);
                property.SetValue(instance, FirestoreValueConversion.ToPropertyValue(value, property.PropertyType, attribute.PropertyName));
            }

            var timestampAttributes = property.GetCustomAttributes(typeof(FirestoreServerTimestampAttribute), true);
            if(timestampAttributes.Any()) {
                var attribute = (FirestoreServerTimestampAttribute) timestampAttributes[0];
                var value = @this[attribute.PropertyName];
                if(value == null) {
                    Debug.WriteLine($"[Plugin.Firebase] Couldn't cast property '{attribute.PropertyName}' of '{targetType}' because value is null");
                } else if(property.PropertyType == typeof(DateTimeOffset) && value is NativeFirebase.Timestamp timestamp) {
                    property.SetValue(instance, timestamp.ToDateTimeOffset());
                } else {
                    Debug.WriteLine($"[Plugin.Firebase] Couldn't cast property '{attribute.PropertyName}' of '{targetType}' because properties that use the {nameof(FirestoreServerTimestampAttribute)} need to be of type {nameof(DateTimeOffset)} and value of type {nameof(NativeFirebase.Timestamp)}");
                }
            }
        }
        return instance;
    }

    private static object? ConvertToObject(Type? targetType, object? value, string? field = null)
    {
        if(value == null) {
            return null;
        } else if(value is Java.Lang.Object javaValue) {
            // maps arrive as JavaDictionary peers, which ToObject converts along with the other peers
            return javaValue.ToObject(targetType, field);
        }

        // values that aren't java peers arrive as CTS-mapped CLR types (string, bool, long, double) and
        // follow the same rules as the java peers above
        return FirestoreValueConversion.ToTargetType(value, targetType, field);
    }

    private static bool IsDictionaryType(Type targetType)
    {
        return targetType.IsGenericType
               && (
                   targetType.GetGenericTypeDefinition() == typeof(IDictionary<,>)
                   || targetType.GetGenericTypeDefinition() == typeof(Dictionary<,>)
               );
    }

    public static IDictionary<string, object?> ToDictionary(this ArrayMap @this)
    {
        var dict = new Dictionary<string, object?>();
        var keys = @this.KeySet();
        if(keys is null) {
            throw new InvalidOperationException("Could not read dictionary keys.");
        }

        foreach(var key in keys) {
            var keyString = key.ToString();
            if(keyString is null) {
                throw new ArgumentException("Dictionary contains a null key.");
            }

            dict[keyString] = @this.Get(keyString).ToObject();
        }
        return dict;
    }

    private static Type GetGenericListType(Type? targetType)
    {
        if(targetType == null || targetType == typeof(object)) {
            return typeof(object);
        }

        var genericType = targetType.GenericTypeArguments.FirstOrDefault();
        if(genericType == null) {
            throw new ArgumentException(
                $"Couldn't get generic list type of targetType {targetType}. Make sure to use a list IList<T> instead of an array T[] as type in your FirestoreObject."
            );
        }
        return genericType;
    }
}