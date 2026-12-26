using System.Reflection;
using System.Runtime.Loader;
using SharedImplementationCompatibility;

var sourceDirectory = Path.GetFullPath(args[0]);
var failed = false;

foreach(var targetFramework in new[] { "net10.0-android", "net10.0-ios" }) {
    var context = new PlatformLoadContext(sourceDirectory, targetFramework);
    try {
        var assembly = context.LoadFromAssemblyPath(typeof(SharedFirebaseAuth).Assembly.Location);
        Activator.CreateInstance(assembly.GetType(typeof(SharedFirebaseAuth).FullName!, throwOnError: true)!);
        Console.WriteLine($"{targetFramework}: loaded {nameof(SharedFirebaseAuth)}.");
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