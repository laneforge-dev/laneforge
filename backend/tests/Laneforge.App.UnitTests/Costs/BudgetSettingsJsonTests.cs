using System.Text.Json;
using Laneforge.App.Costs.Budgets;
using Laneforge.App.Costs.Budgets.Models;
using Laneforge.Contracts.Costs.Models;

namespace Laneforge.App.UnitTests.Costs;

public sealed class BudgetSettingsJsonTests
{
    [Fact]
    public void Budgets_round_trip_with_action_texts()
    {
        var settings = new BudgetSettings { DailyUsd = 5, DailyAtLimit = BudgetLimitActionContract.Warn, PerAgentUsd = 2, WarnAtPercent = 50 };

        var json = JsonSerializer.Serialize(settings, BudgetSettingsJsonContext.Default.BudgetSettings);

        json.Should().Contain("\"dailyAtLimit\": \"warn\"").And.Contain("\"perAgentAtLimit\": \"stop\"").And.Contain("\"weeklyAtLimit\": \"block\"");
        JsonSerializer.Deserialize(json, BudgetSettingsJsonContext.Default.BudgetSettings).Should().Be(settings);
    }

    [Fact]
    public void Unknown_action_text_is_rejected()
    {
        var act = () => JsonSerializer.Deserialize("{\"dailyAtLimit\":\"explode\"}", BudgetSettingsJsonContext.Default.BudgetSettings);

        act.Should().Throw<JsonException>();
    }
}
