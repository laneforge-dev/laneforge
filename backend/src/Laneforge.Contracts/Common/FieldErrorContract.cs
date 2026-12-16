namespace Laneforge.Contracts.Common;

public sealed record FieldErrorContract(string Field, string Code, string Text, IReadOnlyDictionary<string, string> Values);
