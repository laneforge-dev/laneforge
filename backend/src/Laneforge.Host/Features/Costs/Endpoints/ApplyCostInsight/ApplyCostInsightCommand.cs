using Laneforge.Contracts.Features.Settings.Models;

namespace Laneforge.Host.Features.Costs.Endpoints.ApplyCostInsight;

internal sealed record ApplyCostInsightCommand(string Kind) : ICommand<SettingsContract>;
