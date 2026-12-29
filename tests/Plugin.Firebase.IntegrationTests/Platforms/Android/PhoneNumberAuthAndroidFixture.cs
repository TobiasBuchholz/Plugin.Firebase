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
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(60);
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
            "+15555550100",
            Timeout));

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

        var first = await VerifyAsync(sut, phoneNumber);
        Assert.NotNull(first.ResendToken);
        // far less than the 60 seconds native waits for the SMS
        var repeat = await sut.VerifyPhoneNumberAsync(phoneNumber).WaitForTestAsync(
            IntegrationTestTimeouts.Callback,
            "repeat call that native joins to the first verification");
        await Task.Delay(IntegrationTestTimeouts.ShortCallback);

        Assert.Equal(first.VerificationId, repeat.VerificationId);
        Assert.Single(await GetAuthEmulatorCodesAsync(phoneNumber));

        var resend = await sut.VerifyPhoneNumberAsync(phoneNumber, Timeout, first.ResendToken).WaitForTestAsync(
            IntegrationTestTimeouts.PhoneVerification,
            "phone number verification with the resend token");

        Assert.NotEqual(first.VerificationId, resend.VerificationId);
        Assert.Null(await first.RetrievedCredential!.WaitForTestAsync(
            IntegrationTestTimeouts.Callback,
            "end of the replaced verification"));
        var codes = await GetAuthEmulatorCodesAsync(phoneNumber);
        Assert.Equal(2, codes.Count);
        await AssertSignsInAsync(sut, resend, codes[^1]);
    }

    [EmulatorBackendFact]
    public async Task resend_cancels_pending_task_of_replaced_verification()
    {
        var sut = CrossFirebaseAuth.Current;
        var phoneNumber = NewPhoneNumber();
        var first = await VerifyAsync(sut, phoneNumber);

        var replaced = sut.VerifyPhoneNumberAsync(phoneNumber, Timeout, first.ResendToken);
        var resend = sut.VerifyPhoneNumberAsync(phoneNumber, Timeout, first.ResendToken);

        await Assert.ThrowsAnyAsync<System.OperationCanceledException>(
            () => replaced.WaitForTestAsync(IntegrationTestTimeouts.Callback, "replaced resend"));
        // The outcome of the second resend is not asserted. The native SDK can report the codes of two resends that
        // follow each other at once to the callbacks of the first, and the second then ends with a timeout.
        _ = resend.ContinueWith(task => task.Exception, TaskScheduler.Default);
    }

    [EmulatorBackendFact]
    public async Task repeat_call_after_sign_in_returns_used_verification_id_until_native_timeout()
    {
        var sut = CrossFirebaseAuth.Current;
        var phoneNumber = NewPhoneNumber();
        var result = await VerifyAsync(sut, phoneNumber);
        await AssertSignsInAsync(sut, result, Assert.Single(await GetAuthEmulatorCodesAsync(phoneNumber)));

        var repeat = await sut.VerifyPhoneNumberAsync(phoneNumber).WaitForTestAsync(
            IntegrationTestTimeouts.Callback,
            "repeat call after the code was used");

        Assert.Equal(result.VerificationId, repeat.VerificationId);
    }

    [EmulatorBackendFact]
    public async Task verified_number_updates_phone_number_of_user()
    {
        var sut = CrossFirebaseAuth.Current;
        var phoneNumber = NewPhoneNumber();
        await using var user = await AuthTestUserScope.CreateWithUniqueEmailAndPasswordAsync(sut, "update-phone");
        var result = await VerifyAsync(sut, phoneNumber);
        var code = Assert.Single(await GetAuthEmulatorCodesAsync(phoneNumber));

        await sut.CurrentUser!.UpdatePhoneNumberAsync(PhoneAuthProvider.GetCredential(result.VerificationId!, code));

        Assert.Contains(
            sut.CurrentUser!.ProviderInfos ?? Array.Empty<ProviderInfo>(),
            x => x.ProviderId == "phone" && x.PhoneNumber == phoneNumber);
    }

    [EmulatorBackendFact]
    public async Task timeout_of_zero_sends_code_and_retrieves_no_credential()
    {
        var sut = CrossFirebaseAuth.Current;
        var phoneNumber = NewPhoneNumber();

        var result = await sut.VerifyPhoneNumberAsync(phoneNumber, TimeSpan.Zero).WaitForTestAsync(
            IntegrationTestTimeouts.PhoneVerification,
            "phone number verification without SMS retrieval");

        // native reports the timeout right after the sent code
        Assert.Null(await result.RetrievedCredential!.WaitForTestAsync(
            IntegrationTestTimeouts.Callback,
            "native timeout callback"));
        await AssertSignsInAsync(sut, result, Assert.Single(await GetAuthEmulatorCodesAsync(phoneNumber)));
    }

    [Fact]
    public async Task timeout_that_native_rejects_is_wrapped()
    {
        var sut = CrossFirebaseAuth.Current;

        var ex = await Assert.ThrowsAsync<CrossPlatformFirebaseAuthException>(
            () => sut.VerifyPhoneNumberAsync(NewPhoneNumber(), TimeSpan.FromSeconds(121)).WaitForTestAsync(
                IntegrationTestTimeouts.Callback,
                "verification with a timeout over the native maximum"));

        Assert.IsType<Java.Lang.IllegalArgumentException>(ex.InnerException);
    }

    [EmulatorBackendFact]
    public async Task number_verified_without_code_returns_credential_only()
    {
        var sut = CrossFirebaseAuth.Current;
        var phoneNumber = NewPhoneNumber();
        var settings = global::Firebase.Auth.FirebaseAuth.Instance.FirebaseAuthSettings;
        settings.SetAutoRetrievedSmsCodeForPhoneNumber(phoneNumber, "123456");

        try {
            var result = await VerifyAsync(sut, phoneNumber);

            Assert.Null(result.VerificationId);
            Assert.Null(result.ResendToken);
            var credential = await result.RetrievedCredential!.WaitForTestAsync(
                IntegrationTestTimeouts.Callback,
                "credential that native created");
            Assert.Equal("phone", credential!.Provider);
        } finally {
            settings.SetAutoRetrievedSmsCodeForPhoneNumber(null, null);
        }
    }

    [EmulatorBackendTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task calls_for_other_number_do_not_affect_verification(bool otherNumberFails)
    {
        var sut = CrossFirebaseAuth.Current;
        var phoneNumber = NewPhoneNumber();
        var otherNumber = otherNumberFails ? InvalidPhoneNumber : NewPhoneNumber("1650556");

        var first = sut.VerifyPhoneNumberAsync(phoneNumber);
        var other = sut.VerifyPhoneNumberAsync(otherNumber);
        var last = sut.VerifyPhoneNumberAsync(phoneNumber);

        var results = await Task.WhenAll(first, last).WaitForTestAsync(
            IntegrationTestTimeouts.PhoneVerification,
            "both calls for the first phone number");
        Assert.Equal(results[0].VerificationId, results[1].VerificationId);
        if(otherNumberFails) {
            await AssertVerificationFailsAsync(other);
        } else {
            await other.WaitForTestAsync(IntegrationTestTimeouts.PhoneVerification, "verification of the other phone number");
        }
        await AssertSignsInAsync(sut, results[0], Assert.Single(await GetAuthEmulatorCodesAsync(phoneNumber)));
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

    private static Task<PhoneVerificationResult> VerifyAsync(IFirebaseAuth sut, string phoneNumber)
    {
        return sut.VerifyPhoneNumberAsync(phoneNumber).WaitForTestAsync(
            IntegrationTestTimeouts.PhoneVerification,
            "phone number verification");
    }

    private static async Task AssertSignsInAsync(IFirebaseAuth sut, PhoneVerificationResult result, string code)
    {
        var authResult = await sut.SignInWithCredentialAsync(PhoneAuthProvider.GetCredential(result.VerificationId!, code));
        await using var testUser = AuthTestUserScope.TrackCurrentUser(sut);
        Assert.Equal(authResult.User!.Uid, sut.CurrentUser!.Uid);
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