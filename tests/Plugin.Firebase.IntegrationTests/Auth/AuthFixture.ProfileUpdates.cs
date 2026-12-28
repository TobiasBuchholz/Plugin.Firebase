using Plugin.Firebase.Auth;

namespace Plugin.Firebase.IntegrationTests.Auth
{
    public sealed partial class AuthFixture
    {
        [Fact]
        public async Task updates_user_profile()
        {
            const string displayName = "Bruce Wayne";
            var photoUrl = new Uri("https://url.to/image.jpg");
            var sut = CrossFirebaseAuth.Current;
            await using var user = await AuthTestUserScope.CreateWithUniqueEmailAndPasswordAsync(
                sut,
                "update-profile");
            Assert.NotNull(sut.CurrentUser);
            Assert.Null(sut.CurrentUser!.DisplayName);
            Assert.Null(sut.CurrentUser!.PhotoUrl);

            await sut.CurrentUser!.UpdateProfileAsync(
                new UserProfileChangeRequest.Builder()
                    .SetDisplayName(displayName)
                    .SetPhotoUrl(photoUrl)
                    .Build()
            );
            Assert.Equal(displayName, sut.CurrentUser!.DisplayName);
            Assert.Equal(photoUrl, sut.CurrentUser!.PhotoUrl);

            await sut.CurrentUser!.UpdateProfileAsync(
                new UserProfileChangeRequest.Builder()
                    .SetDisplayName(null)
                    .Build()
            );
            Assert.Null(sut.CurrentUser!.DisplayName);
            Assert.Equal(photoUrl, sut.CurrentUser!.PhotoUrl);

            await sut.CurrentUser!.UpdateProfileAsync(
                new UserProfileChangeRequest.Builder()
                    .SetDisplayName(displayName)
                    .Build()
            );
            Assert.Equal(displayName, sut.CurrentUser!.DisplayName);
            Assert.Equal(photoUrl, sut.CurrentUser!.PhotoUrl);

            await sut.CurrentUser!.UpdateProfileAsync(
                new UserProfileChangeRequest.Builder()
                    .SetPhotoUrl(null)
                    .Build()
            );
            Assert.Equal(displayName, sut.CurrentUser!.DisplayName);
            Assert.Null(sut.CurrentUser!.PhotoUrl);

            await sut.CurrentUser!.ReloadAsync();
            Assert.Equal(displayName, sut.CurrentUser!.DisplayName);
#if IOS
            // The native SetAccountInfoRequest leaves out a nil photoURL, so the backend keeps the previous value.
            Assert.Equal(photoUrl, sut.CurrentUser!.PhotoUrl);
#else
            Assert.Null(sut.CurrentUser!.PhotoUrl);
#endif

            await sut.CurrentUser!.UpdateProfileAsync(
                new UserProfileChangeRequest.Builder()
                    .SetPhotoUrl(photoUrl)
                    .Build()
            );
            Assert.Equal(displayName, sut.CurrentUser!.DisplayName);
            Assert.Equal(photoUrl, sut.CurrentUser!.PhotoUrl);

            await sut.CurrentUser!.UpdateProfileAsync(
                new UserProfileChangeRequest.Builder()
                    .SetDisplayName("")
                    .Build()
            );
            Assert.Equal("", sut.CurrentUser!.DisplayName);
            Assert.Equal(photoUrl, sut.CurrentUser!.PhotoUrl);
        }
    }
}