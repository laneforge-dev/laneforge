using Microsoft.CodeAnalysis.Diagnostics;

namespace Laneforge.SourceGenerators.ServiceRegistration.Models;

internal readonly record struct RegistrationTarget(string ClassName, string MethodName, string Namespace)
{
    internal static RegistrationTarget From(AnalyzerConfigOptions options, string assemblyName)
    {
        var root = options.TryGetValue("build_property.RootNamespace", out var value) && value.Length > 0
            ? value
            : assemblyName;
        var identifier = Identifier.FromDottedName(root);
        return new RegistrationTarget(
            identifier + "ServiceCollectionExtensions",
            "Add" + identifier + "Services",
            "Laneforge.DependencyInjection");
    }
}
