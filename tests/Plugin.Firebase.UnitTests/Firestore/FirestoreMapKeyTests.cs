using Plugin.Firebase.Firestore;
using Plugin.Firebase.Firestore.Internal;

namespace Plugin.Firebase.UnitTests;

public class FirestoreMapKeyTests
{
    [Fact]
    public void rejects_field_path_keys()
    {
        foreach(var key in new[] { FieldPath.Of(["scores", "a@b.com"]), FieldPath.Of(["scores"]), FieldPath.DocumentId() }) {
            var exception = Assert.Throws<ArgumentException>(() => FirestoreMapKey.ToFieldName(key));

            Assert.Equal("key", exception.ParamName);
            Assert.Contains("FieldPath keys only work as top-level keys of an update", exception.Message);
            Assert.Throws<ArgumentException>(() => FirestoreMapKey.ThrowIfFieldPath(key));
        }
    }

    [Theory]
    [InlineData("name", "name")]
    [InlineData("scores.a@b.com", "scores.a@b.com")]
    [InlineData(DayOfWeek.Friday, "Friday")]
    [InlineData(7, "7")]
    public void keeps_the_text_of_other_keys(object key, string expected)
    {
        Assert.Equal(expected, FirestoreMapKey.ToFieldName(key));
    }

    [Fact]
    public void rejects_keys_without_text()
    {
        Assert.Throws<ArgumentException>(() => FirestoreMapKey.ToFieldName(new KeyWithoutText()));
    }

    private sealed class KeyWithoutText
    {
        public override string? ToString() => null;
    }
}