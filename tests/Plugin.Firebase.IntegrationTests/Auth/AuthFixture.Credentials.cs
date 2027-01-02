using System.Text.Json;
using Plugin.Firebase.Auth;
using Plugin.Firebase.Core.Exceptions;
using Plugin.Firebase.Functions;
using Plugin.Firebase.IntegrationTests.Functions;

namespace Plugin.Firebase.IntegrationTests.Auth
{
    public sealed partial class AuthFixture
    {
        [Fact]
        public async Task creates_user_with_email_and_password()
        {
            var sut = CrossFirebaseAuth.Current;
            await using var user = await AuthTestUserScope.CreateWithEmailAndPasswordAsync(
                sut,
                IntegrationTestUsers.CreatedUserEmail);

            Assert.NotNull(sut.CurrentUser);
            Assert.Equal(user.User.Uid, sut.CurrentUser!.Uid);
        }


        [Fact]
        public async Task signs_in_user_via_email_and_password()
        {
            var sut = CrossFirebaseAuth.Current;
            var email = IntegrationTestData.UniqueEmail("email-password-sign-in");
            await using var createdUser = await AuthTestUserScope.CreateWithEmailAndPasswordAsync(sut, email);
            await sut.SignOutAsync();

            var user = await sut.SignInWithEmailAndPasswordAsync(email, IntegrationTestUsers.DefaultPassword);

            Assert.Equal(email, user.Email);
            Assert.Equal(createdUser.User.Uid, user.Uid);
            Assert.Equal(email, sut.CurrentUser!.Email);
        }


        [Fact]
        public async Task signs_in_user_with_native_credential()
        {
            var sut = CrossFirebaseAuth.Current;
            var email = IntegrationTestData.UniqueEmail("native-sign-in");
            await using var createdUser = await AuthTestUserScope.CreateWithEmailAndPasswordAsync(sut, email);
            await sut.SignOutAsync();
            var credential = CreateNativeEmailCredential(email, IntegrationTestUsers.DefaultPassword);

            var user = await sut.SignInWithCredentialAsync(credential);

            Assert.Equal(email, user.Email);
            Assert.NotNull(sut.CurrentUser);
            Assert.Equal(email, sut.CurrentUser!.Email);
            Assert.Equal(user.Uid, sut.CurrentUser!.Uid);
        }


        [Fact]
        public async Task throws_error_if_credentials_are_invalid_when_signing_in_user_via_email_and_password()
        {
            var sut = CrossFirebaseAuth.Current;
            var email = IntegrationTestData.UniqueEmail("wrong-password");
            await using var user = await AuthTestUserScope.CreateWithEmailAndPasswordAsync(sut, email);
            await sut.SignOutAsync();

            var ex = await Assert.ThrowsAnyAsync<CrossPlatformFirebaseAuthException>(
                () => sut.SignInWithEmailAndPasswordAsync(email, "000000")
            );

            AuthAssertions.NativeAuthExceptionCaptured(ex);
        }


        [Fact]
        public async Task throws_error_without_creating_user_if_user_does_not_exist_when_signing_in_via_email_and_password()
        {
            var sut = CrossFirebaseAuth.Current;
            var ex = await Assert.ThrowsAnyAsync<CrossPlatformFirebaseAuthException>(
                () => sut.SignInWithEmailAndPasswordAsync(
                    IntegrationTestUsers.MissingUserEmail,
                    IntegrationTestUsers.DefaultPassword)
            );

            AuthAssertions.NativeAuthExceptionCaptured(ex);
            Assert.Null(sut.CurrentUser);
        }


        [AndroidFact]
        public async Task wraps_java_argument_exception_for_empty_email()
        {
            var sut = CrossFirebaseAuth.Current;

            // sign-in rejects the email while it creates the credential, sign-up in the native call itself
            await AssertEmptyEmailAsync(
                () => sut.SignInWithEmailAndPasswordAsync("", IntegrationTestUsers.DefaultPassword));
            await AssertEmptyEmailAsync(
                () => sut.CreateUserAsync("", IntegrationTestUsers.DefaultPassword));

            static async Task AssertEmptyEmailAsync(Func<Task> call)
            {
                var ex = await Assert.ThrowsAsync<CrossPlatformFirebaseAuthException>(call);
                AuthAssertions.NativeAuthExceptionCaptured(ex);
                NativeExceptionAssertions.JavaIllegalArgument(ex);
                Assert.Null(FirebaseAuthErrorClassifier.TryClassify(ex));
            }
        }


        [AndroidFact]
        public void wraps_java_argument_exception_for_empty_emulator_host()
        {
            // the native SDK rejects the host before it changes any state
            var ex = Assert.Throws<CrossPlatformFirebaseAuthException>(
                () => CrossFirebaseAuth.Current.UseEmulator("", 9099));

            NativeExceptionAssertions.JavaIllegalArgument(ex);
        }


        [Fact]
        public async Task throws_cross_platform_exception_for_invalid_native_credential()
        {
            var sut = CrossFirebaseAuth.Current;
            var credential = CreateNativeEmailCredential(
                IntegrationTestData.UniqueEmail("invalid-native-sign-in"),
                "000000");

            var ex = await Assert.ThrowsAnyAsync<CrossPlatformFirebaseAuthException>(
                () => sut.SignInWithCredentialAsync(credential)
            );

            AuthAssertions.NativeAuthExceptionCaptured(ex);
        }


        [Fact]
        public async Task signs_in_user_anonymously()
        {
            var sut = CrossFirebaseAuth.Current;
            Assert.Null(sut.CurrentUser);

            await using var user = await AuthTestUserScope.SignInAnonymouslyAsync(sut);
            Assert.NotNull(user.User);
            Assert.NotNull(sut.CurrentUser);
            Assert.True(user.User.IsAnonymous);
        }


        [Fact]
        public async Task links_anonymous_user_with_email_and_password()
        {
            var sut = CrossFirebaseAuth.Current;
            await using var anonymousUser = await AuthTestUserScope.SignInAnonymouslyAsync(sut);
            var email = IntegrationTestData.UniqueEmail("link-anonymous");

            var linkedUser = await sut.LinkWithEmailAndPasswordAsync(email, IntegrationTestUsers.DefaultPassword);

            Assert.Equal(anonymousUser.User.Uid, linkedUser.Uid);
            Assert.Equal(anonymousUser.User.Uid, sut.CurrentUser!.Uid);
            Assert.False(linkedUser.IsAnonymous);
            Assert.False(sut.CurrentUser!.IsAnonymous);
            Assert.Equal(email, linkedUser.Email);
            Assert.Equal(email, sut.CurrentUser!.Email);
        }


        [Fact]
        public async Task links_anonymous_user_with_native_credential()
        {
            var sut = CrossFirebaseAuth.Current;
            await using var anonymousUser = await AuthTestUserScope.SignInAnonymouslyAsync(sut);
            var email = IntegrationTestData.UniqueEmail("native-link");
            var credential = CreateNativeEmailCredential(email, IntegrationTestUsers.DefaultPassword);

            var linkedUser = await sut.LinkWithCredentialAsync(credential);

            Assert.Equal(anonymousUser.User.Uid, linkedUser.Uid);
            Assert.NotNull(sut.CurrentUser);
            Assert.Equal(anonymousUser.User.Uid, sut.CurrentUser!.Uid);
            Assert.False(linkedUser.IsAnonymous);
            Assert.False(sut.CurrentUser!.IsAnonymous);
            Assert.Equal(email, linkedUser.Email);
            Assert.Equal(email, sut.CurrentUser!.Email);
        }


        [Fact]
        public async Task unlinks_email_password_provider_from_linked_user()
        {
            var sut = CrossFirebaseAuth.Current;
            await using var user = await AuthTestUserScope.SignInAnonymouslyAsync(sut);
            var linkedUser = await sut.LinkWithEmailAndPasswordAsync(
                IntegrationTestData.UniqueEmail("unlink-provider"),
                IntegrationTestUsers.DefaultPassword);

            Assert.NotNull(linkedUser.ProviderInfos);
            Assert.Contains(linkedUser.ProviderInfos, x => x.ProviderId == "password");

            Assert.NotNull(sut.CurrentUser);
            await sut.CurrentUser!.UnlinkAsync("password");
            await sut.CurrentUser!.ReloadAsync();

            Assert.DoesNotContain(sut.CurrentUser!.ProviderInfos ?? Array.Empty<ProviderInfo>(), x => x.ProviderId == "password");
        }

        [Fact]
        public async Task reauthenticates_user_with_email_and_password()
        {
            var sut = CrossFirebaseAuth.Current;
            var email = IntegrationTestData.UniqueEmail("reauth-email-password");
            await using var user = await AuthTestUserScope.CreateWithEmailAndPasswordAsync(sut, email);
            var uid = user.User.Uid;

            await sut.CurrentUser!.ReauthenticateWithEmailAndPasswordAsync(
                email,
                IntegrationTestUsers.DefaultPassword);
            await sut.CurrentUser!.UpdatePasswordAsync(IntegrationTestUsers.UpdatedPassword);

            Assert.NotNull(sut.CurrentUser);
            Assert.Equal(uid, sut.CurrentUser!.Uid);

            await sut.SignOutAsync();
            await Assert.ThrowsAnyAsync<CrossPlatformFirebaseAuthException>(
                () => sut.SignInWithEmailAndPasswordAsync(
                    email,
                    IntegrationTestUsers.DefaultPassword)
            );

            var updatedUser = await sut.SignInWithEmailAndPasswordAsync(
                email,
                IntegrationTestUsers.UpdatedPassword);
            Assert.Equal(uid, updatedUser.Uid);
        }


        [Fact]
        public async Task throws_error_if_reauthenticating_with_invalid_email_password()
        {
            var sut = CrossFirebaseAuth.Current;
            var email = IntegrationTestData.UniqueEmail("reauth-invalid");
            await using var user = await AuthTestUserScope.CreateWithEmailAndPasswordAsync(sut, email);

            var ex = await Assert.ThrowsAnyAsync<CrossPlatformFirebaseAuthException>(
                () => sut.CurrentUser!.ReauthenticateWithEmailAndPasswordAsync(email, "000000")
            );

            AuthAssertions.NativeAuthExceptionCaptured(ex);
        }

        private static global::Firebase.Auth.AuthCredential CreateNativeEmailCredential(
            string email,
            string password
        )
        {
#if ANDROID
            return global::Firebase.Auth.EmailAuthProvider.GetCredential(email, password);
#elif IOS
            return global::Firebase.Auth.EmailAuthProvider.GetCredentialFromPassword(email, password);
#else
            throw new PlatformNotSupportedException();
#endif
        }

    }
}