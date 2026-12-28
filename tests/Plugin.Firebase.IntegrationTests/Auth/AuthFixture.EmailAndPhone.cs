using System.Text.Json;
using Plugin.Firebase.Auth;
using Plugin.Firebase.Core.Exceptions;
using Plugin.Firebase.Functions;
using Plugin.Firebase.IntegrationTests.Functions;

namespace Plugin.Firebase.IntegrationTests.Auth
{
    public sealed partial class AuthFixture
    {
        private static PhoneAuthResendToken? _phoneAuthResendToken;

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


        [EmulatorBackendFact]
        public async Task links_anonymous_user_with_email_link_credential_on_auth_emulator()
        {
            var sut = CrossFirebaseAuth.Current;
            await using var user = await AuthTestUserScope.SignInAnonymouslyAsync(sut);
            var email = IntegrationTestData.UniqueEmail("email-link-credential");
            await sut.SendSignInLink(email, CreateActionCodeSettings());
            var emailLink = await GetLatestAuthEmulatorEmailLinkAsync(email, "EMAIL_SIGNIN");

            var linkedUser = await sut.CurrentUser!.LinkWithCredentialAsync(
                EmailAuthProvider.GetCredentialWithLink(email, emailLink));

            Assert.Equal(user.User.Uid, linkedUser.Uid);
            Assert.Equal(email, sut.CurrentUser!.Email);
        }


        [OptInFact(
            IntegrationTestOptions.RunPhoneAuthTestsEnvironmentVariableName,
            IntegrationTestOptions.RunPhoneAuthTestsAndroidSystemPropertyName)]
        public async Task signs_in_user_via_phone_number_when_enabled()
        {
            var sut = CrossFirebaseAuth.Current;
            await sut.SignOutAsync();
            var credential = await VerifyConfiguredPhoneNumberAsync(sut);

            var user = await sut.SignInWithCredentialAsync(credential);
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
            await using var user = await AuthTestUserScope.SignInAnonymouslyAsync(sut);
            var credential = await VerifyConfiguredPhoneNumberAsync(sut);

            var linkedUser = await sut.CurrentUser!.LinkWithCredentialAsync(credential);

            Assert.Equal(sut.CurrentUser!.Uid, linkedUser.Uid);
            Assert.Contains(sut.CurrentUser!.ProviderInfos ?? Array.Empty<ProviderInfo>(), x => x.ProviderId == "phone");
        }


        [OptInFact(
            IntegrationTestOptions.RunPhoneAuthTestsEnvironmentVariableName,
            IntegrationTestOptions.RunPhoneAuthTestsAndroidSystemPropertyName)]
        public async Task updates_user_phone_number_when_enabled()
        {
            var sut = CrossFirebaseAuth.Current;
            await using var user = await AuthTestUserScope.CreateWithUniqueEmailAndPasswordAsync(
                sut,
                "update-phone");
            Assert.NotNull(sut.CurrentUser);
            var credential = await VerifyConfiguredPhoneNumberAsync(sut);

            await sut.CurrentUser!.UpdatePhoneNumberAsync(credential);

            Assert.Contains(sut.CurrentUser!.ProviderInfos ?? Array.Empty<ProviderInfo>(), x => x.ProviderId == "phone");
        }


        [Fact]
        public async Task update_phone_number_rejects_credential_of_other_provider()
        {
            var sut = CrossFirebaseAuth.Current;
            await using var user = await AuthTestUserScope.SignInAnonymouslyAsync(sut);
            var credential = EmailAuthProvider.GetCredential("user@example.com", "password");

            await Assert.ThrowsAsync<ArgumentException>(
                () => sut.CurrentUser!.UpdatePhoneNumberAsync(credential));
        }


        private static async Task<AuthCredential> VerifyConfiguredPhoneNumberAsync(IFirebaseAuth sut)
        {
            var phoneNumber = IntegrationTestData.GetRequiredConfigurationValue(
                IntegrationTestOptions.PhoneAuthNumberEnvironmentVariableName,
                IntegrationTestOptions.PhoneAuthNumberAndroidSystemPropertyName);
            var verificationCode = IntegrationTestData.GetRequiredConfigurationValue(
                IntegrationTestOptions.PhoneAuthCodeEnvironmentVariableName,
                IntegrationTestOptions.PhoneAuthCodeAndroidSystemPropertyName);

            // on Android a repeat call returns the ID that an earlier test has used, so ask for a new code
            var verification = OperatingSystem.IsAndroid() && _phoneAuthResendToken is { } resendToken
                ? sut.VerifyPhoneNumberAsync(phoneNumber, TimeSpan.FromSeconds(60), resendToken)
                : sut.VerifyPhoneNumberAsync(phoneNumber);
            var result = await verification.WaitForTestAsync(
                IntegrationTestTimeouts.PhoneVerification,
                "phone number verification");
            if(OperatingSystem.IsAndroid()) {
                _phoneAuthResendToken = result.ResendToken;
            }

            return PhoneAuthProvider.GetCredential(result.VerificationId!, verificationCode);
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