using ObjCRuntime;

namespace Plugin.Firebase.Core.Platforms.iOS;

// Other Plugin.Firebase packages compile against this type through InternalsVisibleTo and ship
// separately from Core. Treat its member signatures as a binary contract: changing or removing one
// breaks already-published packages at run time.
internal static class NativeNumber
{
    // CFBoolean and signed bytes can both report "c". Cache only the handles of the two
    // immortal singletons, since callers can dispose the shared managed wrappers.
    private static readonly NativeHandle BooleanTrue = NSNumber.FromBoolean(true).Handle;
    private static readonly NativeHandle BooleanFalse = NSNumber.FromBoolean(false).Handle;

    // Keep the width and signedness reported by Foundation. Callers that need exact
    // NSDecimalNumber digits must read those separately before converting to a primitive.
    internal static object Read(NSNumber number)
    {
        if(number.Handle == BooleanTrue || number.Handle == BooleanFalse) {
            return number.BoolValue;
        }

        return number.ObjCType switch {
            "B" => number.BoolValue,
            "c" => number.SByteValue,
            "C" => number.ByteValue,
            "s" => number.Int16Value,
            "S" => number.UInt16Value,
            "i" => number.Int32Value,
            "I" => number.UInt32Value,
            "Q" or "L" => number.UInt64Value,
            "f" => number.FloatValue,
            "d" => number.DoubleValue,
            _ => number.Int64Value
        };
    }
}