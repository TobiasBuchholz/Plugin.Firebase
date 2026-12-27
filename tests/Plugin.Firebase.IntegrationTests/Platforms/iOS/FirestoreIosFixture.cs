using System.Reflection;
using Plugin.Firebase.Firestore.Platforms.iOS.Extensions;
using NSNumber = Foundation.NSNumber;
using NSObject = Foundation.NSObject;

namespace Plugin.Firebase.IntegrationTests.Firestore;

[Collection("Sequential")]
[TestLogging]
[IntegrationTestFixture(IntegrationTestPackage.Firestore)]
[Preserve(AllMembers = true)]
public sealed class FirestoreIosFixture
{
    [IosFact]
    public void reads_booleans_after_the_shared_number_is_disposed()
    {
        // Get the values from FromBoolean only: it returns the shared wrapper, while new NSNumber(true)
        // registers another one for the same native object and the test would dispose that instead.
        AssertReadsBooleans();

        using(NSNumber.FromBoolean(true)) { }
        using(NSNumber.FromBoolean(false)) { }

        AssertReadsBooleans();

        using var signedChar = new NSNumber((sbyte) 1);
        Assert.Throws<InvalidCastException>(() => signedChar.ToObject(typeof(bool)));
    }

    [IosFact]
    public void conversions_cache_no_managed_native_objects()
    {
        // The test above only catches a cached wrapper if it runs before other tests write booleans: each write
        // registers a new wrapper, so FromBoolean no longer returns the cached one. This doesn't depend on the order.
        var fields = typeof(NSObjectExtensions).GetFields(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);

        Assert.NotEmpty(fields);
        Assert.DoesNotContain(fields, field => typeof(NSObject).IsAssignableFrom(field.FieldType));
    }

    private static void AssertReadsBooleans()
    {
        Assert.Equal(true, NSNumber.FromBoolean(true).ToObject(typeof(bool)));
        Assert.Equal(false, NSNumber.FromBoolean(false).ToObject(typeof(bool)));
    }
}