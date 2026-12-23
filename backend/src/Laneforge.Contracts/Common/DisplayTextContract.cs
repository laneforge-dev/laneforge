namespace Laneforge.Contracts.Common;

public sealed record DisplayTextContract(string Code, string Text, IReadOnlyDictionary<string, string> Values);
