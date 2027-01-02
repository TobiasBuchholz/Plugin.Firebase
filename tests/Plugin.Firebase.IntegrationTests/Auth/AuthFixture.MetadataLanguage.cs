using Plugin.Firebase.Auth;
using Plugin.Firebase.Core.Exceptions;

namespace Plugin.Firebase.IntegrationTests.Auth
{
    public sealed partial class AuthFixture
    {
#if ANDROID
        private static global::Firebase.Auth.FirebaseAuth NativeAuth => global::Firebase.Auth.FirebaseAuth.Instance;
#elif IOS
        private static global::Firebase.Auth.Auth NativeAuth => global::Firebase.Auth.Auth.DefaultInstance!;
#endif

        [Fact]
        public void preserves_native_language_when_creating_and_recreating_auth()
        {
            var native = NativeAuth;
            var original = native.LanguageCode;
            try {
                native.UseAppLanguage();
                var appLanguage = native.LanguageCode;
                var customLanguage = appLanguage == "fr" ? "de" : "fr";

                CrossFirebaseAuth.Dispose();
                native.LanguageCode = customLanguage;
                var sut = CrossFirebaseAuth.Current;
                Assert.Equal(customLanguage, native.LanguageCode);

                sut.UseAppLanguage();
                Assert.Equal(appLanguage, native.LanguageCode);
                sut.LanguageCode = customLanguage;
                Assert.Equal(customLanguage, native.LanguageCode);

                CrossFirebaseAuth.Dispose();
                Assert.NotSame(sut, CrossFirebaseAuth.Current);
                Assert.Equal(customLanguage, native.LanguageCode);
            }
            finally {
#if ANDROID
                // Android cannot restore an unset language.
                if(original == null) {
                    native.UseAppLanguage();
                } else {
                    native.LanguageCode = original;
                }
#elif IOS
                native.LanguageCode = original;
#endif
            }
        }

#if ANDROID
        [AndroidFact]
        public void rejects_null_and_empty_language_codes()
        {
            var sut = CrossFirebaseAuth.Current;
            NativeExceptionAssertions.JavaIllegalArgument(
                Assert.Throws<CrossPlatformFirebaseAuthException>(() => { sut.LanguageCode = null; }));
            NativeExceptionAssertions.JavaIllegalArgument(
                Assert.Throws<CrossPlatformFirebaseAuthException>(() => { sut.LanguageCode = ""; }));
        }
#elif IOS
        [IosFact]
        public void clears_language_code_with_null()
        {
            var native = NativeAuth;
            var original = native.LanguageCode;
            try {
                var sut = CrossFirebaseAuth.Current;
                sut.LanguageCode = "fr";
                sut.LanguageCode = null;
                Assert.Null(native.LanguageCode);
            }
            finally {
                native.LanguageCode = original;
            }
        }
#endif

        [Fact]
        public async Task exposes_user_metadata_and_provider_infos_after_sign_in()
        {
            var sut = CrossFirebaseAuth.Current;
            var email = IntegrationTestData.UniqueEmail("user-metadata");
            await using var user = await AuthTestUserScope.CreateWithEmailAndPasswordAsync(sut, email);

            Assert.False(string.IsNullOrWhiteSpace(user.User.ProviderId));
            Assert.NotNull(user.User.ProviderInfos);
            Assert.Contains(user.User.ProviderInfos, x => x.Email == email);
            Assert.NotNull(user.User.Metadata);
            Assert.NotEqual(default, user.User.Metadata.CreationDate);
            Assert.NotEqual(default, user.User.Metadata.LastSignInDate);
        }
    }
}