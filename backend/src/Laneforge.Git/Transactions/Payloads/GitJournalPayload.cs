using System.Text.Json.Serialization;

namespace Laneforge.Git.Transactions.Payloads;

[JsonPolymorphic(TypeDiscriminatorPropertyName = "type")]
[JsonDerivedType(typeof(InitUndo), "init")]
[JsonDerivedType(typeof(CommitUndo), "commit")]
[JsonDerivedType(typeof(MergeUndo), "merge")]
[JsonDerivedType(typeof(StashPushUndo), "stash-push")]
[JsonDerivedType(typeof(PendingRefUndo), "pending-ref")]
[JsonDerivedType(typeof(StagedWorktreeUndo), "staged-worktree")]
[JsonDerivedType(typeof(PublishBranchFinalize), "publish-branch")]
[JsonDerivedType(typeof(StagedWorktreeFinalize), "staged-worktree-finalize")]
internal abstract record GitJournalPayload;
