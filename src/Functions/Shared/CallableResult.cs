namespace Plugin.Firebase.Functions;

internal static class CallableResult
{
    // Core keeps the native width. Callable results expose integers as long and floating-point values
    // as double. Convert.ToInt64 throws for an oversized ulong before any precision is lost.
    internal static object FromPrimitive(object value)
    {
        return value switch {
            sbyte or byte or short or ushort or int or uint or ulong => Convert.ToInt64(value),
            float single => (double) single,
            _ => value
        };
    }
}