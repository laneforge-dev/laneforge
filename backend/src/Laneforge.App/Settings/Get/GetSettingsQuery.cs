using Laneforge.Contracts.Settings.Models;
using Mediator;

namespace Laneforge.App.Settings.Get;

public sealed record GetSettingsQuery : IQuery<SettingsContract>;
