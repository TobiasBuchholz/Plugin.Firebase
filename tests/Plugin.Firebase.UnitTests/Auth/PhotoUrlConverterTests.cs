using Plugin.Firebase.Auth.Internal;

namespace Plugin.Firebase.UnitTests.Auth;

public class PhotoUrlConverterTests
{
    [Theory]
    [InlineData("https://url.to/image.jpg", true)]
    [InlineData("https://url.to/my%20image%2F1.jpg?alt=media", true)]
    [InlineData("images/ada.jpg", false)]
    [InlineData("not a url", false)]
    [InlineData("%%%", false)]
    [InlineData("", false)]
    public void keeps_the_stored_text(string value, bool isAbsolute)
    {
        var uri = PhotoUrlConverter.ToUri(value);

        Assert.NotNull(uri);
        Assert.Equal(isAbsolute, uri.IsAbsoluteUri);
        Assert.Equal(value, uri.OriginalString);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("http://")]
    [InlineData("http://host:port/image.jpg")]
    [InlineData("http://ho st/image.jpg")]
    public void returns_null_without_a_value_or_for_one_that_uri_cannot_parse(string? value)
    {
        Assert.Null(PhotoUrlConverter.ToUri(value));
    }
}
