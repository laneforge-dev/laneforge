namespace Laneforge.Host.Common.Validation;

internal sealed record ValidationFailure(string PropertyName, string ErrorMessage);
