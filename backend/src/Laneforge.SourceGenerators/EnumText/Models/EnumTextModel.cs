namespace Laneforge.SourceGenerators.EnumText.Models;

internal readonly record struct EnumTextModel(
    string Namespace,
    string EnumName,
    string FullyQualifiedEnum,
    string Accessibility,
    string HintPrefix,
    EquatableArray<EnumTextMember> Members);
