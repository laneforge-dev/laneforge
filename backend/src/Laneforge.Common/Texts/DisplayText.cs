using Laneforge.Common.Errors;

namespace Laneforge.Common.Texts;

public sealed record DisplayText(string Code, string Text, IReadOnlyDictionary<string, string> Values)
{
    public static DisplayText Plain(string code, string text) => new(code, text, ErrorValues.Empty);
}
