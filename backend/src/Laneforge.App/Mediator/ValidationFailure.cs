namespace Laneforge.App.Mediator;

internal sealed record ValidationFailure(string PropertyName, DisplayText Error);
