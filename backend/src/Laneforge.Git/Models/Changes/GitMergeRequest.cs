namespace Laneforge.Git.Models.Changes;

public sealed record GitMergeRequest(string Revision, GitMergeMode Mode);
