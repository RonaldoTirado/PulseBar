using System.Reflection;

namespace Pulsebar.Core.Tests;

public class CoreDependencyTests
{
    private const string WindowsOnlyPrefix = "Microsoft.Win32.";

    private static readonly string RuntimeDirectory = Path.GetDirectoryName(typeof(object).Assembly.Location)!;

    [Fact]
    public void CoreReferencesOnlyTheBaseClassLibrary()
    {
        var externalReferences = Assembly.Load("Pulsebar.Core")
            .GetReferencedAssemblies()
            .Select(reference => reference.Name!)
            .Where(name => !BelongsToBaseClassLibrary(name));

        Assert.Empty(externalReferences);
    }

    private static bool BelongsToBaseClassLibrary(string assemblyName)
    {
        return !assemblyName.StartsWith(WindowsOnlyPrefix, StringComparison.Ordinal)
            && File.Exists(Path.Combine(RuntimeDirectory, $"{assemblyName}.dll"));
    }
}
