using System.Reflection;
using System.Runtime.Versioning;
using Xunit;

namespace ShotBinder.Core.Tests;

public sealed class CoreArchitectureTests
{
    private static readonly string[] ForbiddenAssemblyPrefixes =
    [
        "ShotBinder.App",
        "ShotBinder.Infrastructure",
        "Microsoft.UI.Xaml",
        "Microsoft.WindowsAppSDK",
        "Microsoft.Windows.",
        "Windows."
    ];

    [Fact]
    public void Core_targets_platform_neutral_net10()
    {
        var targetFramework = LoadCoreAssembly()
            .GetCustomAttribute<TargetFrameworkAttribute>()
            ?.FrameworkName;

        Assert.Equal(".NETCoreApp,Version=v10.0", targetFramework);
    }

    [Fact]
    public void Core_does_not_reference_windows_or_application_assemblies()
    {
        var forbiddenReferences = LoadCoreAssembly()
            .GetReferencedAssemblies()
            .Select(reference => reference.Name)
            .Where(name => name is not null
                && ForbiddenAssemblyPrefixes.Any(prefix =>
                    name.StartsWith(prefix, StringComparison.Ordinal)))
            .ToArray();

        Assert.Empty(forbiddenReferences);
    }

    private static Assembly LoadCoreAssembly()
    {
        return Assembly.Load(new AssemblyName("ShotBinder.Core"));
    }
}
