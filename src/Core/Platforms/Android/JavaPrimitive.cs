using System.Diagnostics.CodeAnalysis;

namespace Plugin.Firebase.Core.Platforms.Android;

// Other Plugin.Firebase packages compile against this type through InternalsVisibleTo and ship
// separately from Core. Treat its member signatures as a binary contract: changing or removing one
// breaks already-published packages at run time.
internal static class JavaPrimitive
{
    // Java collection bindings can return the same value boxed or already unboxed.
    // Keep the original width so each consumer can apply its own conversion rules.
    internal static bool TryRead(object? value, [NotNullWhen(true)] out object? primitive)
    {
        primitive = value switch {
            string or bool or int or long or float or double => value,
            Java.Lang.ICharSequence text => text.ToString(),
            Java.Lang.Boolean flag => flag.BooleanValue(),
            Java.Lang.Integer integer => integer.IntValue(),
            Java.Lang.Long integer => integer.LongValue(),
            Java.Lang.Float number => number.FloatValue(),
            Java.Lang.Double number => number.DoubleValue(),
            _ => null
        };
        return primitive != null;
    }
}