using Laneforge.Host.Features.Settings.Extensions;
using System.Globalization;
using Laneforge.Core.CostAnalysis.Budgets;

namespace Laneforge.Host.Features.Costs.Services;

[ScopedService]
internal sealed class BudgetSettingsService(BudgetSettingsCache cache, ILaneforgeDatabase database)
{
    public BudgetSettings Current => cache.Current;

    public async Task<BudgetSettings> LoadAsync(CancellationToken cancellationToken)
    {
        var values = await database.Settings.GetAllAsync(cancellationToken);
        cache.Current = new BudgetSettings(
            Read(values, SettingKeys.DailyBudget),
            Read(values, SettingKeys.WeeklyBudget),
            Read(values, SettingKeys.MonthlyBudget),
            Read(values, SettingKeys.AgentBudget),
            values.TryGetValue(SettingKeys.BudgetWarnAtPercent, out var warnText)
            && int.TryParse(warnText, NumberStyles.Integer, CultureInfo.InvariantCulture, out var warn)
            && warn is >= BudgetSettings.MinimumWarnAtPercent and <= BudgetSettings.MaximumWarnAtPercent
                ? warn
                : BudgetSettings.DefaultWarnAtPercent,
            values.TryGetValue(SettingKeys.BudgetAtLimit, out var atLimit)
            && Enum.TryParse<BudgetLimitAction>(atLimit, out var action)
                ? action
                : BudgetLimitAction.WarnOnly);
        return Current;
    }

    public async Task<BudgetSettings> UpdateAsync(BudgetSettings settings, CancellationToken cancellationToken)
    {
        await database.SaveSettingAsync(SettingKeys.DailyBudget, Write(settings.DailyUsd), cancellationToken);
        await database.SaveSettingAsync(SettingKeys.WeeklyBudget, Write(settings.WeeklyUsd), cancellationToken);
        await database.SaveSettingAsync(SettingKeys.MonthlyBudget, Write(settings.MonthlyUsd), cancellationToken);
        await database.SaveSettingAsync(SettingKeys.AgentBudget, Write(settings.PerAgentUsd), cancellationToken);
        await database.SaveSettingAsync(
            SettingKeys.BudgetWarnAtPercent,
            settings.WarnAtPercent.ToString(CultureInfo.InvariantCulture),
            cancellationToken);
        await database.SaveSettingAsync(SettingKeys.BudgetAtLimit, settings.AtLimit.ToString(), cancellationToken);
        return await LoadAsync(cancellationToken);
    }

    private static double? Read(IReadOnlyDictionary<string, string> values, string key) =>
        values.TryGetValue(key, out var text)
        && double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var value)
        && value > 0
            ? value
            : null;

    private static string? Write(double? value) =>
        value is > 0 ? value.Value.ToString("R", CultureInfo.InvariantCulture) : null;
}
