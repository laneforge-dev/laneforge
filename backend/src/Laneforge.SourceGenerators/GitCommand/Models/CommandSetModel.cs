namespace Laneforge.SourceGenerators.GitCommand.Models;

internal readonly record struct CommandSetModel(
    CommandSetKind Kind,
    string Namespace,
    string EnumName,
    string FullyQualifiedEnum,
    string Accessibility,
    string HintPrefix,
    string? FullyQualifiedEntry,
    EquatableArray<CommandMember> Members);
