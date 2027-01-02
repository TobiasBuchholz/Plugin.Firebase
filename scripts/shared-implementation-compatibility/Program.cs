using System.Reflection;
using System.Runtime.Loader;
using Plugin.Firebase.Auth;
using SharedImplementationCompatibility;

var sourceDirectory = Path.GetFullPath(args[0]);
var failed = false;

foreach(var targetFramework in new[] { "net10.0-android", "net10.0-ios" }) {
    var context = new PlatformLoadContext(sourceDirectory, targetFramework);
    try {
        var assembly = context.LoadFromAssemblyPath(typeof(SharedFirebaseAuth).Assembly.Location);
        Activator.CreateInstance(assembly.GetType(typeof(SharedFirebaseAuth).FullName!, throwOnError: true)!);
        Console.WriteLine($"{targetFramework}: loaded {nameof(SharedFirebaseAuth)}.");

        // There is no native Firebase runtime in this process. A support check must work before SDK initialization.
        var authAssembly = context.LoadFromAssemblyName(typeof(CrossFirebaseAuth).Assembly.GetName());
        var auth = authAssembly.GetType(typeof(CrossFirebaseAuth).FullName!, throwOnError: true)!;
        if(auth.GetProperty(nameof(CrossFirebaseAuth.IsSupported))!.GetValue(null) is not true) {
            throw new InvalidOperationException($"{targetFramework}: expected Auth to be supported.");
        }
    } catch(TypeLoadException e) {
        failed = true;
        Console.Error.WriteLine($"{targetFramework}: {e.Message}");
    }
}

return failed ? 1 : 0;

/// <summary>
/// Resolves the plugin assemblies from the platform build output instead of the net10.0 assemblies next to this program.
/// </summary>
internal sealed class PlatformLoadContext(string sourceDirectory, string targetFramework) : AssemblyLoadContext(targetFramework)
{
    private const string Prefix = "Plugin.Firebase.";

    protected override Assembly? Load(AssemblyName assemblyName)
    {
        var name = assemblyName.Name!;
        return name.StartsWith(Prefix)
            ? LoadFromAssemblyPath(Path.Combine(sourceDirectory, name[Prefix.Length..], "bin", "Release", Name!, $"{name}.dll"))
            : null;
    }
}