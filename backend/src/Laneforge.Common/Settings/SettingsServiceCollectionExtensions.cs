using System.Text.Json.Serialization.Metadata;
using System.Text.RegularExpressions;
using Laneforge.Common.Abstraction.Settings;
using Laneforge.Common.Resets;
using Microsoft.Extensions.DependencyInjection;

namespace Laneforge.Common.Settings;

public static partial class SettingsServiceCollectionExtensions
{
    public static IServiceCollection AddSettingsGroup<T>(
        this IServiceCollection services,
        string name,
        JsonTypeInfo<T> typeInfo,
        Func<T> defaults) where T : class
    {
        if (!NamePattern().IsMatch(name))
        {
            throw new ArgumentException("Settings names must be lowercase kebab-case and contain 2 to 32 characters.", nameof(name));
        }

        services.AddSingleton(new SettingsGroup<T>(name, typeInfo, defaults));
        services.AddSingleton<ISettings<T>, JsonSettings<T>>();
        services.AddResettable<ISettings<T>>();
        return services;
    }

    [GeneratedRegex("^[a-z][a-z0-9-]{1,31}$", RegexOptions.CultureInvariant)]
    private static partial Regex NamePattern();
}
