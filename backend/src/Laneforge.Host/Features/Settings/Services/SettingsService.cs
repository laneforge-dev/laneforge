using System.Diagnostics;
using Laneforge.Host.Features.Settings.Extensions;
using Laneforge.Contracts.Features.Settings.Models;
using Laneforge.Core.Agents.Common;
using Laneforge.Host.Abstraction.Settings;
using Laneforge.Host.Features.Agents.Services;

namespace Laneforge.Host.Features.Settings.Services;

[ScopedService]
internal sealed class SettingsService(
    ILaneforgeDatabase database,
    AgentExecutableSettings executableSettings,
    AgentVendorCatalog vendorCatalog,
    IAgentToolsCache toolsCache,
    SessionDiscovery sessionDiscovery)
{
    public async Task<SettingsContract> GetAsync(CancellationToken cancellationToken)
    {
        var values = await database.Settings.GetAllAsync(cancellationToken);
        return new SettingsContract(
            values.GetValueOrDefault(SettingKeys.DefaultAgentMode) ?? AgentModes.AcceptEdits,
            values.GetValueOrDefault(SettingKeys.ClaudeExecutablePath),
            values.GetValueOrDefault(SettingKeys.CodexExecutablePath),
            ReadPreferredVendor(values),
            ReadFlag(values, SettingKeys.ConciseResponses),
            ReadFlag(values, SettingKeys.CompactCommandOutput),
            values.GetValueOrDefault(SettingKeys.Editor),
            ReadFlag(values, SettingKeys.DiscoverSessions));
    }

    public async Task<SettingsContract> UpdateAgentDefaultsAsync(
        bool? conciseResponses,
        bool? compactCommandOutput,
        CancellationToken cancellationToken)
    {
        if (conciseResponses is { } concise)
        {
            await database.SaveSettingAsync(SettingKeys.ConciseResponses, WriteFlag(concise), cancellationToken);
        }

        if (compactCommandOutput is { } compact)
        {
            await database.SaveSettingAsync(SettingKeys.CompactCommandOutput, WriteFlag(compact), cancellationToken);
        }

        return await GetAsync(cancellationToken);
    }

    public async Task<SettingsContract> UpdateAsync(SettingsContract settings, CancellationToken cancellationToken)
    {
        await database.SaveSettingAsync(SettingKeys.DefaultAgentMode, settings.DefaultMode, cancellationToken);
        await database.SaveSettingAsync(SettingKeys.ClaudeExecutablePath, Normalize(settings.ClaudePath), cancellationToken);
        await database.SaveSettingAsync(SettingKeys.CodexExecutablePath, Normalize(settings.CodexPath), cancellationToken);
        await database.SaveSettingAsync(
            SettingKeys.PreferredVendor,
            WritePreferredVendor(settings.PreferredVendor),
            cancellationToken);
        await database.SaveSettingAsync(SettingKeys.ConciseResponses, WriteFlag(settings.ConciseResponses), cancellationToken);
        await database.SaveSettingAsync(SettingKeys.CompactCommandOutput, WriteFlag(settings.CompactCommandOutput), cancellationToken);
        await database.SaveSettingAsync(SettingKeys.Editor, Normalize(settings.Editor), cancellationToken);
        await database.SaveSettingAsync(SettingKeys.DiscoverSessions, WriteFlag(settings.DiscoverSessions), cancellationToken);
        var stored = await GetAsync(cancellationToken);
        Apply(stored);
        return stored;
    }

    public async Task LoadAsync(CancellationToken cancellationToken) => Apply(await GetAsync(cancellationToken));

    private void Apply(SettingsContract settings)
    {
        executableSettings.SetPath(vendorCatalog.GetRequired(AgentVendor.ClaudeCode).ExecutableName, settings.ClaudePath);
        executableSettings.SetPath(vendorCatalog.GetRequired(AgentVendor.Codex).ExecutableName, settings.CodexPath);
        toolsCache.Clear();
        sessionDiscovery.Enabled = settings.DiscoverSessions;
    }

    private static bool ReadFlag(IReadOnlyDictionary<string, string> values, string key) =>
        values.TryGetValue(key, out var text) && bool.TryParse(text, out var value) && value;

    private static AgentVendorContract ReadPreferredVendor(IReadOnlyDictionary<string, string> values)
    {
        if (!values.TryGetValue(SettingKeys.PreferredVendor, out var value))
        {
            return AgentVendorContract.ClaudeCode;
        }

        return value switch
        {
            nameof(AgentVendor.ClaudeCode) => AgentVendorContract.ClaudeCode,
            nameof(AgentVendor.Codex) => AgentVendorContract.Codex,
            _ => throw new InvalidOperationException(
                $"Setting '{SettingKeys.PreferredVendor}' has unknown value '{value}'.")
        };
    }

    private static string WritePreferredVendor(AgentVendorContract vendor) => vendor switch
    {
        AgentVendorContract.ClaudeCode => nameof(AgentVendor.ClaudeCode),
        AgentVendorContract.Codex => nameof(AgentVendor.Codex),
        _ => throw new UnreachableException()
    };

    private static string WriteFlag(bool value) => value ? "true" : "false";

    private static string? Normalize(string? path) => string.IsNullOrWhiteSpace(path) ? null : path.Trim();
}
