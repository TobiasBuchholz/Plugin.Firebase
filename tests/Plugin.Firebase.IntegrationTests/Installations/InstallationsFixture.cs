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
        var token = await CrossFirebaseInstallations.Current.GetTokenAsync();
        var refreshedToken = await CrossFirebaseInstallations.Current.GetTokenAsync(forceRefresh: true);

        Assert.False(string.IsNullOrWhiteSpace(token));
        Assert.False(string.IsNullOrWhiteSpace(refreshedToken));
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