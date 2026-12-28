using Plugin.Firebase.Auth;

namespace Plugin.Firebase.UnitTests.Auth;

public class UserProfileChangeRequestTests
{
    [Fact]
    public void build_without_values_marks_no_fields_for_update()
    {
        var sut = new UserProfileChangeRequest.Builder().Build();

        Assert.False(sut.UpdatesDisplayName);
        Assert.Null(sut.DisplayName);
        Assert.False(sut.UpdatesPhotoUrl);
        Assert.Null(sut.PhotoUrl);
    }

    [Fact]
    public void set_display_name_tracks_null_value()
    {
        var sut = new UserProfileChangeRequest.Builder()
            .SetDisplayName(null)
            .Build();

        Assert.True(sut.UpdatesDisplayName);
        Assert.Null(sut.DisplayName);
        Assert.False(sut.UpdatesPhotoUrl);
    }

    [Fact]
    public void set_photo_url_tracks_null_value()
    {
        var sut = new UserProfileChangeRequest.Builder()
            .SetPhotoUrl(null)
            .Build();

        Assert.False(sut.UpdatesDisplayName);
        Assert.True(sut.UpdatesPhotoUrl);
        Assert.Null(sut.PhotoUrl);
    }

    [Fact]
    public void build_captures_current_builder_values()
    {
        var builder = new UserProfileChangeRequest.Builder()
            .SetDisplayName("Ada")
            .SetPhotoUrl(new Uri("https://url.to/ada.jpg"));

        var sut = builder.Build();
        builder.SetDisplayName("Grace").SetPhotoUrl(null);

        Assert.True(sut.UpdatesDisplayName);
        Assert.Equal("Ada", sut.DisplayName);
        Assert.True(sut.UpdatesPhotoUrl);
        Assert.Equal(new Uri("https://url.to/ada.jpg"), sut.PhotoUrl);
    }
}