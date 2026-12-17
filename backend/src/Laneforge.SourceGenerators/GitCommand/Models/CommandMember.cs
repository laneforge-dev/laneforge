namespace Laneforge.SourceGenerators.GitCommand.Models;

internal readonly record struct CommandMember(
    string Name,
    string Words,
    string Text,
    CommandUndo Undo,
    CommandFinalize Finalize);
