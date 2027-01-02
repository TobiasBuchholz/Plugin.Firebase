using Plugin.Firebase.Core.Platforms.Android;
using AuthLists = Plugin.Firebase.Auth.Platforms.Android.Extensions.ListExtensions;
using FirestoreLists = Plugin.Firebase.Firestore.Platforms.Android.Extensions.ListExtensions;
using JavaList = Android.Runtime.JavaList;

namespace Plugin.Firebase.IntegrationTests.Core;

[Collection("Sequential")]
[TestLogging]
[IntegrationTestFixture(IntegrationTestPackage.Core)]
[Preserve(AllMembers = true)]
public sealed class CoreAndroidFixture
{
    [AndroidFact]
    public void reads_boxed_and_unboxed_collection_values_without_changing_width()
    {
        const long aboveExactDouble = (1L << 53) + 1;
        object[] expected = { false, true, 0, 1, aboveExactDouble, 1.25f, 1.25d, "text" };
        Java.Lang.Object[] boxed = {
            Java.Lang.Boolean.ValueOf(false), Java.Lang.Boolean.ValueOf(true),
            Java.Lang.Integer.ValueOf(0), Java.Lang.Integer.ValueOf(1),
            Java.Lang.Long.ValueOf(aboveExactDouble), Java.Lang.Float.ValueOf(1.25f),
            Java.Lang.Double.ValueOf(1.25d), new Java.Lang.String("text")
        };

        using var list = new JavaList();
        for(var i = 0; i < expected.Length; i++) {
            Assert.True(JavaPrimitive.TryRead(boxed[i], out var native));
            Assert.Equal(expected[i], native);
            Assert.True(JavaPrimitive.TryRead(expected[i], out var managed));
            Assert.Same(expected[i], managed);
            list.Add(boxed[i]);
        }

        Assert.False(JavaPrimitive.TryRead(list, out _));
        Assert.Equal(expected, AuthLists.ToList(list).Cast<object>());
        Assert.Equal(expected, FirestoreLists.ToList(list).Cast<object>());
    }
}