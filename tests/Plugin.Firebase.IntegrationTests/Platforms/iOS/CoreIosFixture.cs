using System.Reflection;
using Plugin.Firebase.Core.Platforms.iOS;
using AuthNumbers = Plugin.Firebase.Auth.Platforms.iOS.Extensions.NSObjectExtensions;
using FirestoreNumbers = Plugin.Firebase.Firestore.Platforms.iOS.Extensions.NSObjectExtensions;
using NSNumber = Foundation.NSNumber;
using NSObject = Foundation.NSObject;

namespace Plugin.Firebase.IntegrationTests.Core;

[Collection("Sequential")]
[TestLogging]
[IntegrationTestFixture(IntegrationTestPackage.Core)]
[Preserve(AllMembers = true)]
public sealed class CoreIosFixture
{
    [IosFact]
    public void distinguishes_booleans_from_numeric_zero_one_and_signed_bytes()
    {
        Assert.Equal(false, NativeNumber.Read(NSNumber.FromBoolean(false)));
        Assert.Equal(true, NativeNumber.Read(NSNumber.FromBoolean(true)));
        foreach(var number in new sbyte[] { -1, 0, 1 }) {
            using var signedByte = new NSNumber(number);
            var value = NativeNumber.Read(signedByte);
            // Foundation can store a small integer in a wider representation.
            Assert.IsNotType<bool>(value);
            Assert.Equal(number, Convert.ToSByte(value));
            Assert.Equal(number, AuthNumbers.ToObject(signedByte, typeof(sbyte)));
            Assert.Equal(number, FirestoreNumbers.ToObject(signedByte, typeof(sbyte)));
        }

        foreach(var number in new[] { 0, 1 }) {
            using var integer = new NSNumber(number);
            Assert.Equal(number, NativeNumber.Read(integer));
            Assert.Equal(number, AuthNumbers.ToObject(integer, typeof(int)));
            Assert.Equal(number, FirestoreNumbers.ToObject(integer, typeof(int)));
            Assert.Throws<InvalidCastException>(() => AuthNumbers.ToObject(integer, typeof(bool)));
            Assert.Throws<InvalidCastException>(() => FirestoreNumbers.ToObject(integer, typeof(bool)));
        }
    }

    [IosFact]
    public void reads_booleans_after_the_shared_number_is_disposed()
    {
        // FromBoolean returns the shared wrapper; see the Firestore fixture for why new NSNumber(true) isn't used.
        AssertReadsBooleans();

        using(NSNumber.FromBoolean(true)) { }
        using(NSNumber.FromBoolean(false)) { }

        AssertReadsBooleans();
    }

    private static void AssertReadsBooleans()
    {
        Assert.Equal(true, NativeNumber.Read(NSNumber.FromBoolean(true)));
        Assert.Equal(false, NativeNumber.Read(NSNumber.FromBoolean(false)));
        Assert.Equal(true, AuthNumbers.ToObject(NSNumber.FromBoolean(true), typeof(bool)));
        Assert.Equal(false, AuthNumbers.ToObject(NSNumber.FromBoolean(false), typeof(bool)));
    }

    [IosFact]
    public void preserves_integer_precision_until_the_requested_conversion()
    {
        const long aboveExactDouble = (1L << 53) + 1;
        const ulong aboveSignedRange = (1UL << 63) + 1;
        using var signed = new NSNumber(aboveExactDouble);
        using var unsigned = new NSNumber(aboveSignedRange);

        Assert.Equal(aboveExactDouble, NativeNumber.Read(signed));
        Assert.Equal(aboveSignedRange, NativeNumber.Read(unsigned));
        Assert.Equal(aboveSignedRange, AuthNumbers.ToObject(unsigned));
        Assert.Equal(aboveSignedRange, FirestoreNumbers.ToObject(unsigned));
        Assert.Throws<OverflowException>(() => AuthNumbers.ToObject(unsigned, typeof(long)));
        Assert.Throws<OverflowException>(() => FirestoreNumbers.ToObject(unsigned, typeof(long)));
    }

    [IosFact]
    public void conversions_cache_no_managed_native_objects()
    {
        // Other tests can register a new wrapper before the disposal test runs (#908).
        var fields = typeof(NativeNumber).GetFields(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
        Assert.NotEmpty(fields);
        Assert.DoesNotContain(fields, field => typeof(NSObject).IsAssignableFrom(field.FieldType));
    }
}