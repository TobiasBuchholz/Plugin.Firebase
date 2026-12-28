using Plugin.Firebase.Installations;

namespace Plugin.Firebase.IntegrationTests.Installations;

[Collection("Sequential")]
[TestLogging]
[IntegrationTestFixture(IntegrationTestPackage.Installations)]
[Preserve(AllMembers = true)]
public partial class InstallationsFixture
{
    [Fact]
    public void disposes_and_reacquires_installations_singleton()
    {
        var first = CrossFirebaseInstallations.Current;

        CrossFirebaseInstallations.Dispose();

        var second = CrossFirebaseInstallations.Current;
        Assert.NotNull(second);
        Assert.NotSame(first, second);
    }

    [RealFirebaseFact]
    public async Task gets_stable_installation_id()
    {
        var firstInstallationId = await CrossFirebaseInstallations.Current.GetIdAsync();
        var secondInstallationId = await CrossFirebaseInstallations.Current.GetIdAsync();

        Assert.False(string.IsNullOrWhiteSpace(firstInstallationId));
        Assert.Equal(firstInstallationId, secondInstallationId);
    }

    [RealFirebaseFact]
    public async Task gets_installation_tokens()
    {
        var installations = CrossFirebaseInstallations.Current;
        var initial = await installations.GetTokenAsync(forceRefresh: false);
        var refreshed = await installations.GetTokenAsync(forceRefresh: true);

        foreach(var result in new[] { initial, refreshed }) {
            Assert.False(string.IsNullOrWhiteSpace(result.Token));
            // Reads the other platform's property on purpose, to check that it is null.
#pragma warning disable CA1416
#if ANDROID
            Assert.Null(result.ExpirationDate);
            Assert.True(result.TokenLifetime > TimeSpan.Zero);
#elif IOS
            Assert.True(result.ExpirationDate > DateTimeOffset.UnixEpoch);
            Assert.Null(result.TokenLifetime);
#endif
#pragma warning restore CA1416
        }
    }

    [RealFirebaseOptInFact(IntegrationTestOptions.RunInstallationsDeleteTestsEnvironmentVariableName)]
    public async Task deletes_installation_when_enabled_via_environment()
    {
        var installationIdBeforeDelete = await CrossFirebaseInstallations.Current.GetIdAsync();
        await CrossFirebaseInstallations.Current.DeleteAsync();
        var installationIdAfterDelete = await CrossFirebaseInstallations.Current.GetIdAsync();

        Assert.False(string.IsNullOrWhiteSpace(installationIdAfterDelete));
        Assert.NotEqual(installationIdBeforeDelete, installationIdAfterDelete);
    }
}