using Laneforge.Contracts.Settings.Models;
using Mediator;

namespace Laneforge.App.Costs.Insights.Apply;

public sealed record ApplyCostInsightCommand(string Kind) : ICommand<SettingsContract>;
