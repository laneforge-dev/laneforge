using System.Runtime.CompilerServices;
using VerifyTests;
using VerifyXunit;

namespace Laneforge.SourceGenerators.UnitTests.Infrastructure;

internal static class ModuleInitializer
{
    [ModuleInitializer]
    internal static void Initialize()
    {
        VerifySourceGenerators.Initialize();
        Verifier.UseProjectRelativeDirectory("Snapshots");
        VerifierSettings.ScrubLinesWithReplace(static line => line.Replace("\r\n", "\n", StringComparison.Ordinal));
    }
}
