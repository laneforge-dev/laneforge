using System.Text.Json.Serialization;
using Laneforge.App.Costs.Budgets.Models;

namespace Laneforge.App.Costs.Budgets;

[JsonSourceGenerationOptions(
    WriteIndented = true,
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    Converters = [typeof(BudgetLimitActionJsonConverter)])]
[JsonSerializable(typeof(BudgetSettings))]
internal sealed partial class BudgetSettingsJsonContext : JsonSerializerContext;
