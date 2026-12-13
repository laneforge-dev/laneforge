namespace Laneforge.SourceGenerators.ServiceRegistration.Candidates;

internal static class PlatformConditionFactory
{
    private const string SupportedAttributeName = "System.Runtime.Versioning.SupportedOSPlatformAttribute";
    private const string UnsupportedAttributeName = "System.Runtime.Versioning.UnsupportedOSPlatformAttribute";

    internal static string? Create(INamedTypeSymbol implementationType)
    {
        var supported = new List<string>();
        var unsupported = new List<string>();
        foreach (var attribute in implementationType.GetAttributes())
        {
            if (attribute.ConstructorArguments.Length != 1
                || attribute.ConstructorArguments[0].Value is not string { Length: > 0 } platform)
            {
                continue;
            }

            switch (attribute.AttributeClass?.ToDisplayString())
            {
                case SupportedAttributeName:
                    supported.Add(Check(platform));
                    break;
                case UnsupportedAttributeName:
                    unsupported.Add("!" + Check(platform));
                    break;
            }
        }

        var parts = new List<string>();
        if (supported.Count > 0)
        {
            var distinct = supported.Distinct().OrderBy(static check => check, StringComparer.Ordinal).ToList();
            parts.Add(distinct.Count == 1 ? distinct[0] : "(" + string.Join(" || ", distinct) + ")");
        }

        parts.AddRange(unsupported.Distinct().OrderBy(static check => check, StringComparer.Ordinal));
        return parts.Count == 0 ? null : string.Join(" && ", parts);
    }

    private static string Check(string platform)
    {
        var name = new string(platform.TakeWhile(static character => !char.IsDigit(character)).ToArray())
            .ToLowerInvariant();
        return name switch
        {
            "windows" => "global::System.OperatingSystem.IsWindows()",
            "macos" or "osx" => "global::System.OperatingSystem.IsMacOS()",
            "linux" => "global::System.OperatingSystem.IsLinux()",
            "freebsd" => "global::System.OperatingSystem.IsFreeBSD()",
            "android" => "global::System.OperatingSystem.IsAndroid()",
            "ios" => "global::System.OperatingSystem.IsIOS()",
            _ => $"global::System.OperatingSystem.IsOSPlatform(\"{name}\")"
        };
    }
}
