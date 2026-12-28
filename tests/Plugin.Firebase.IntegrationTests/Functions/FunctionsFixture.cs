using Plugin.Firebase.Functions;

namespace Plugin.Firebase.IntegrationTests.Functions;

[Collection("Sequential")]
[TestLogging]
[IntegrationTestFixture(IntegrationTestPackage.Functions)]
[Preserve(AllMembers = true)]
public sealed partial class FunctionsFixture
{
    private const string RegionalFunctionsRegion = "southamerica-east1";
    private const string RegionalPingFunctionName = "regionalPing";
    private const long RegionalPingOutputValue = 541;

    private static void RestoreDefaultFunctionsConfiguration()
    {
        ResetFunctionsToDefaultRegion();
        ConfigureFunctionsEmulator();
    }

    private static void ResetFunctionsToDefaultRegion()
    {
        CrossFirebaseFunctions.Initialize(null);
        CrossFirebaseFunctions.Dispose();
    }

    private static void ConfigureFunctionsEmulator()
    {
        var functions = IntegrationTestEnvironment.FunctionsEmulatorEndpoint;
        CrossFirebaseFunctions.Current.UseEmulator(functions.Host, functions.Port);
    }
}