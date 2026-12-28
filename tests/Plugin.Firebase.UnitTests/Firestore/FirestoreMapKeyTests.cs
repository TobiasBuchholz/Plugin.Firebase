using Plugin.Firebase.Firestore;
using Plugin.Firebase.Firestore.Internal;

namespace Plugin.Firebase.UnitTests;

public class FirestoreMapKeyTests
{
    [Theory]
    [InlineData("name")]
    [InlineData("scores.a@b.com")]
    [InlineData("")]
    public void keeps_string_keys(string key)
    {
        Assert.Equal(key, FirestoreMapKey.ToFieldName(key));
    }

    [Fact]
    public void rejects_keys_that_are_not_strings()
    {
        var keys = new object?[] {
            7, 7L, DayOfWeek.Friday, Guid.Empty, FieldPath.Of(["scores", "a@b.com"]), FieldPath.DocumentId(), null
        };

        foreach(var key in keys) {
            var exception = Assert.Throws<ArgumentException>(() => FirestoreMapKey.ToFieldName(key));

            Assert.Equal("key", exception.ParamName);
            Assert.Contains($"a key of type {key?.GetType().ToString() ?? "null"} ", exception.Message);
        }
    }
}