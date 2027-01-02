using System.Text.Json;
using Plugin.Firebase.Auth;
using Plugin.Firebase.Core.Exceptions;
using Plugin.Firebase.Functions;
using Plugin.Firebase.IntegrationTests.Functions;
#if ANDROID
using CoreCrossFirebase = Plugin.Firebase.Core.Platforms.Android.CrossFirebase;
#endif

namespace Plugin.Firebase.IntegrationTests.Auth
{
    public sealed partial class AuthFixture
    {
        [EmulatorBackendFact]
        public async Task signs_in_user_via_email_link_on_auth_emulator()
        {
            var sut = CrossFirebaseAuth.Current;
            var email = IntegrationTestData.UniqueEmail("email-link");
            var actionCodeSettings = CreateActionCodeSettings();

            await sut.SendSignInLink(email, actionCodeSettings);
            var emailLink = await GetLatestAuthEmulatorEmailLinkAsync(email, "EMAIL_SIGNIN");

            Assert.True(sut.IsSignInWithEmailLink(emailLink));

            var user = await sut.SignInWithEmailLinkAsync(email, emailLink);
            await using var testUser = AuthTestUserScope.TrackCurrentUser(sut);

            Assert.Equal(email, user.Email);
            Assert.Equal(email, sut.CurrentUser!.Email);
        }


#if ANDROID
        [AndroidFact]
        public async Task preserves_android_activity_locator_exception()
        {
            var sut = CrossFirebaseAuth.Current;
            var original = CoreCrossFirebase.ActivityLocator;
            Assert.NotNull(original);
            var failure = new Java.Lang.IllegalStateException("No activity");
            try {
                CoreCrossFirebase.RegisterActivityLocator(() => {
                    Assert.True(MainThread.IsMainThread);
                    throw failure;
                });
                var exception = await Assert.ThrowsAsync<Java.Lang.IllegalStateException>(
                    () => sut.VerifyPhoneNumberAsync("not-a-phone-number").WaitForTestAsync(
                        IntegrationTestTimeouts.Callback,
                        "Android activity lookup")
                );
                Assert.Same(failure, exception);
            }
            finally {
                CoreCrossFirebase.RegisterActivityLocator(original);
            }
        }

        [AndroidFact]
        public async Task wraps_java_argument_exception_for_empty_phone_number()
        {
            // The native options builder rejects the number before sending any SMS.
            var exception = await Assert.ThrowsAsync<CrossPlatformFirebaseAuthException>(
                () => CrossFirebaseAuth.Current.VerifyPhoneNumberAsync("").WaitForTestAsync(
                    IntegrationTestTimeouts.Callback,
                    "Android phone number validation")
            );
            NativeExceptionAssertions.JavaIllegalArgument(exception);
        }
#endif

        [OptInFact(
            IntegrationTestOptions.RunPhoneAuthTestsEnvironmentVariableName,
            IntegrationTestOptions.RunPhoneAuthTestsAndroidSystemPropertyName)]
        public async Task signs_in_user_via_phone_number_when_enabled()
        {
            var sut = CrossFirebaseAuth.Current;
            var phoneNumber = IntegrationTestData.GetRequiredConfigurationValue(
                IntegrationTestOptions.PhoneAuthNumberEnvironmentVariableName,
                IntegrationTestOptions.PhoneAuthNumberAndroidSystemPropertyName);
            var verificationCode = IntegrationTestData.GetRequiredConfigurationValue(
                IntegrationTestOptions.PhoneAuthCodeEnvironmentVariableName,
                IntegrationTestOptions.PhoneAuthCodeAndroidSystemPropertyName);

            await sut.SignOutAsync();
            await sut.VerifyPhoneNumberAsync(phoneNumber).WaitForTestAsync(
                IntegrationTestTimeouts.PhoneVerification,
                "phone number verification before sign-in");

            var user = await sut.SignInWithPhoneNumberVerificationCodeAsync(verificationCode);
            await using var testUser = AuthTestUserScope.TrackCurrentUser(sut, deleteOnDispose: false);

            Assert.NotNull(user);
            Assert.Equal(user.Uid, sut.CurrentUser!.Uid);
        }


        [OptInFact(
            IntegrationTestOptions.RunPhoneAuthTestsEnvironmentVariableName,
            IntegrationTestOptions.RunPhoneAuthTestsAndroidSystemPropertyName)]
        public async Task verify_phone_number_faults_for_invalid_number_when_enabled()
        {
            // OnVerificationFailed must fault the returned task, not leave it completed
            var sut = CrossFirebaseAuth.Current;
            var ex = await Assert.ThrowsAnyAsync<CrossPlatformFirebaseAuthException>(
                () => sut.VerifyPhoneNumberAsync("not-a-phone-number").WaitForTestAsync(
                    IntegrationTestTimeouts.PhoneVerification,
                    "invalid phone number verification failure")
            );

            AuthAssertions.NativeAuthExceptionCaptured(ex);
        }


        [OptInFact(
            IntegrationTestOptions.RunPhoneAuthTestsEnvironmentVariableName,
            IntegrationTestOptions.RunPhoneAuthTestsAndroidSystemPropertyName)]
        public async Task links_signed_in_user_with_phone_number_when_enabled()
        {
            var sut = CrossFirebaseAuth.Current;
            var phoneNumber = IntegrationTestData.GetRequiredConfigurationValue(
                IntegrationTestOptions.PhoneAuthNumberEnvironmentVariableName,
                IntegrationTestOptions.PhoneAuthNumberAndroidSystemPropertyName);
            var verificationCode = IntegrationTestData.GetRequiredConfigurationValue(
                IntegrationTestOptions.PhoneAuthCodeEnvironmentVariableName,
                IntegrationTestOptions.PhoneAuthCodeAndroidSystemPropertyName);

            await using var user = await AuthTestUserScope.SignInAnonymouslyAsync(sut);
            await sut.VerifyPhoneNumberAsync(phoneNumber).WaitForTestAsync(
                IntegrationTestTimeouts.PhoneVerification,
                "phone number verification before linking");

            var linkedUser = await sut.LinkWithPhoneNumberVerificationCodeAsync(verificationCode);

            Assert.Equal(sut.CurrentUser!.Uid, linkedUser.Uid);
            Assert.Contains(sut.CurrentUser!.ProviderInfos ?? Array.Empty<ProviderInfo>(), x => x.ProviderId == "phone");
        }


        [OptInFact(
            IntegrationTestOptions.RunPhoneAuthTestsEnvironmentVariableName,
            IntegrationTestOptions.RunPhoneAuthTestsAndroidSystemPropertyName)]
        public async Task updates_user_phone_number_when_enabled()
        {
            var sut = CrossFirebaseAuth.Current;
            var verificationId = IntegrationTestData.GetRequiredConfigurationValue(
                IntegrationTestOptions.PhoneAuthVerificationIdEnvironmentVariableName,
                IntegrationTestOptions.PhoneAuthVerificationIdAndroidSystemPropertyName);
            var verificationCode = IntegrationTestData.GetRequiredConfigurationValue(
                IntegrationTestOptions.PhoneAuthCodeEnvironmentVariableName,
                IntegrationTestOptions.PhoneAuthCodeAndroidSystemPropertyName);

            await using var user = await AuthTestUserScope.CreateWithUniqueEmailAndPasswordAsync(
                sut,
                "update-phone");
            Assert.NotNull(sut.CurrentUser);
            await sut.CurrentUser!.UpdatePhoneNumberAsync(verificationId, verificationCode);

            Assert.Contains(sut.CurrentUser!.ProviderInfos ?? Array.Empty<ProviderInfo>(), x => x.ProviderId == "phone");
        }


        [Fact]
        public async Task sends_verification_email()
        {
            var sut = CrossFirebaseAuth.Current;
            await using var user = await AuthTestUserScope.SignInOrCreateWithEmailAndPasswordAsync(
                sut,
                IntegrationTestUsers.VerificationEmail,
                deleteOnDispose: false);
            Assert.NotNull(sut.CurrentUser);

            await sut.CurrentUser!.SendEmailVerificationAsync();
        }


        [EmulatorBackendFact]
        public async Task sends_verification_email_with_action_code_settings()
        {
            var sut = CrossFirebaseAuth.Current;
            await using var user = await AuthTestUserScope.CreateWithUniqueEmailAndPasswordAsync(
                sut,
                "verification-settings");
            Assert.NotNull(sut.CurrentUser);

            await sut.CurrentUser!.SendEmailVerificationAsync(CreateActionCodeSettings());
        }


        [Fact]
        public async Task sends_password_reset_email_for_current_user()
        {
            var sut = CrossFirebaseAuth.Current;
            await using var user = await AuthTestUserScope.CreateWithUniqueEmailAndPasswordAsync(
                sut,
                "pw-reset-current");

            await sut.SendPasswordResetEmailAsync();
        }


        [Fact]
        public async Task sends_password_reset_email_for_explicit_email()
        {
            var sut = CrossFirebaseAuth.Current;
            await using var user = await AuthTestUserScope.CreateWithUniqueEmailAndPasswordAsync(
                sut,
                "pw-reset-explicit");
            var email = user.Email ?? throw new InvalidOperationException("Expected scoped user email.");

            await sut.SendPasswordResetEmailAsync(email);
        }

    }
}