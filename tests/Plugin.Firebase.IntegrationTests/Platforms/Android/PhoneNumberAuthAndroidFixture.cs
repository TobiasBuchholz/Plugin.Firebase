using System.Text.Json;
using Android.OS;
using Plugin.Firebase.Auth;
using Plugin.Firebase.Auth.Platforms.Android.PhoneNumber;
using Plugin.Firebase.Core.Exceptions;

namespace Plugin.Firebase.IntegrationTests.Auth;

[Collection("Sequential")]
[TestLogging]
[IntegrationTestFixture(IntegrationTestPackage.Auth)]
[Preserve(AllMembers = true)]
public sealed class PhoneNumberAuthAndroidFixture
{
    // the Auth emulator rejects numbers without a leading +
    private const string InvalidPhoneNumber = "123";
    private static readonly HttpClient HttpClient = new();

    [Fact]
    public async Task verification_from_background_thread_starts_on_main_thread()
    {
        var lookedUpOnMainThread = false;
        var sut = new PhoneNumberAuth();

        // the activity lookup fails, so the native SDK is never called
        Task task = Task.Run(() => sut.VerifyPhoneNumberAsync(
            () => {
                lookedUpOnMainThread = Looper.MainLooper!.Equals(Looper.MyLooper());
                throw new InvalidOperationException("no activity");
            },
            "+15555550100"));

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => task.WaitForTestAsync(IntegrationTestTimeouts.Callback, "verification start posted to the main thread"));
        Assert.True(lookedUpOnMainThread);
    }

    [Fact]
    public async Task verification_start_on_main_thread_runs_before_returning()
    {
        await MainThread.InvokeOnMainThreadAsync(() => {
            var started = false;
            var expected = new TaskCompletionSource<int>().Task;

            var task = PhoneNumberAuth.StartOnMainThread(() => {
                started = true;
                return expected;
            });

            Assert.True(started);
            Assert.Same(expected, task);
        });
    }

    [EmulatorBackendFact]
    public async Task repeat_call_sends_no_new_code_until_resend_token_is_passed()
    {
        var sut = CrossFirebaseAuth.Current;
        var phoneNumber = NewPhoneNumber();

        var token = await sut.VerifyPhoneNumberAsync(phoneNumber, null).WaitForTestAsync(
            IntegrationTestTimeouts.PhoneVerification,
            "first phone number verification");
        Assert.NotNull(token);
        // far less than the 60 seconds native waits for the SMS
        await sut.VerifyPhoneNumberAsync(phoneNumber).WaitForTestAsync(
            IntegrationTestTimeouts.Callback,
            "repeat call that native joins to the first verification");
        await Task.Delay(IntegrationTestTimeouts.ShortCallback);

        Assert.Single(await GetAuthEmulatorCodesAsync(phoneNumber));

        await sut.VerifyPhoneNumberAsync(phoneNumber, token).WaitForTestAsync(
            IntegrationTestTimeouts.PhoneVerification,
            "phone number verification with the resend token");

        var codes = await GetAuthEmulatorCodesAsync(phoneNumber);
        Assert.Equal(2, codes.Count);
        var user = await sut.SignInWithPhoneNumberVerificationCodeAsync(codes[^1]);
        await using var testUser = AuthTestUserScope.TrackCurrentUser(sut);
        Assert.Equal(user.Uid, sut.CurrentUser!.Uid);
    }

    [EmulatorBackendFact]
    public async Task resend_cancels_pending_task_of_replaced_verification()
    {
        var sut = CrossFirebaseAuth.Current;
        var phoneNumber = NewPhoneNumber();
        var token = await sut.VerifyPhoneNumberAsync(phoneNumber, null).WaitForTestAsync(
            IntegrationTestTimeouts.PhoneVerification,
            "first phone number verification");

        var replaced = sut.VerifyPhoneNumberAsync(phoneNumber, token);
        var resend = sut.VerifyPhoneNumberAsync(phoneNumber, token);

        await Assert.ThrowsAnyAsync<System.OperationCanceledException>(
            () => replaced.WaitForTestAsync(IntegrationTestTimeouts.Callback, "replaced resend"));
        await resend.WaitForTestAsync(IntegrationTestTimeouts.PhoneVerification, "second resend");
    }

    [EmulatorBackendFact]
    public async Task repeat_call_after_sign_in_completes_until_native_timeout()
    {
        var sut = CrossFirebaseAuth.Current;
        var phoneNumber = NewPhoneNumber();
        await sut.VerifyPhoneNumberAsync(phoneNumber).WaitForTestAsync(
            IntegrationTestTimeouts.PhoneVerification,
            "phone number verification");
        await AssertCodeSignsInAsync(sut, phoneNumber);

        await sut.VerifyPhoneNumberAsync(phoneNumber).WaitForTestAsync(
            IntegrationTestTimeouts.Callback,
            "repeat call after the code was used");
    }

    [EmulatorBackendFact]
    public async Task code_stays_usable_after_verification_of_other_number_fails()
    {
        var sut = CrossFirebaseAuth.Current;
        var phoneNumber = NewPhoneNumber();
        await sut.VerifyPhoneNumberAsync(phoneNumber).WaitForTestAsync(
            IntegrationTestTimeouts.PhoneVerification,
            "phone number verification");

        await AssertVerificationFailsAsync(sut.VerifyPhoneNumberAsync(InvalidPhoneNumber));

        await AssertCodeSignsInAsync(sut, phoneNumber);
    }

    [EmulatorBackendTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task returning_to_earlier_number_completes_and_uses_its_code(bool otherNumberFails)
    {
        var sut = CrossFirebaseAuth.Current;
        var phoneNumber = NewPhoneNumber();
        var otherNumber = otherNumberFails ? InvalidPhoneNumber : NewPhoneNumber("1650556");

        var first = sut.VerifyPhoneNumberAsync(phoneNumber);
        var other = sut.VerifyPhoneNumberAsync(otherNumber);
        var last = sut.VerifyPhoneNumberAsync(phoneNumber);

        await Task.WhenAll(first, last).WaitForTestAsync(
            IntegrationTestTimeouts.PhoneVerification,
            "both calls for the first phone number");
        if(otherNumberFails) {
            await AssertVerificationFailsAsync(other);
        } else {
            await other.WaitForTestAsync(IntegrationTestTimeouts.PhoneVerification, "verification of the other phone number");
        }
        await AssertCodeSignsInAsync(sut, phoneNumber);
    }

    // a new number, so no native verification from an earlier test is joined
    private static string NewPhoneNumber(string prefix = "1650555")
    {
        return $"+{prefix}{Random.Shared.Next(1000, 10000)}";
    }

    private static async Task AssertVerificationFailsAsync(Task verification)
    {
        await Assert.ThrowsAsync<CrossPlatformFirebaseAuthException>(
            () => verification.WaitForTestAsync(
                IntegrationTestTimeouts.PhoneVerification,
                "failed verification of an invalid phone number"));
    }

    private static async Task AssertCodeSignsInAsync(IFirebaseAuth sut, string phoneNumber)
    {
        var code = Assert.Single(await GetAuthEmulatorCodesAsync(phoneNumber));
        var user = await sut.SignInWithPhoneNumberVerificationCodeAsync(code);
        await using var testUser = AuthTestUserScope.TrackCurrentUser(sut);
        Assert.Equal(user.Uid, sut.CurrentUser!.Uid);
    }

    private static async Task<IReadOnlyList<string>> GetAuthEmulatorCodesAsync(string phoneNumber)
    {
        var endpoint = IntegrationTestEnvironment.AuthEmulatorEndpoint;
        var uri = $"http://{endpoint.Host}:{endpoint.Port}/emulator/v1/projects/{IntegrationTestEnvironment.ProjectId}/verificationCodes";
        using var document = JsonDocument.Parse(await HttpClient.GetStringAsync(uri));
        return document.RootElement
            .GetProperty("verificationCodes")
            .EnumerateArray()
            .Where(x => x.GetProperty("phoneNumber").GetString() == phoneNumber)
            .Select(x => x.GetProperty("code").GetString()!)
            .ToList();
    }
}