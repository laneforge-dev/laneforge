using Laneforge.Contracts.Sessions.Models;
using Mediator;

namespace Laneforge.App.Sessions.PendingInputs.Dismiss;

public sealed record DismissPendingInputCommand(Guid PendingInputId) : ICommand<PendingInputContract>;
