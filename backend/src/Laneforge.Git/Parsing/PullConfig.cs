namespace Laneforge.Git.Parsing;

internal readonly record struct PullConfig(bool Rebase, bool FastForwardOnly);
