using Laneforge.Agents.Models.Events;
using Laneforge.Agents.Models.PendingInputs;
using Laneforge.Agents.Models.Sessions;
using Laneforge.Agents.Models.UsageLimits;
using Laneforge.App.Live.Models;
using Laneforge.App.Sessions.Observed;
using Laneforge.Contracts.Costs.Models;
using Laneforge.Contracts.Media.Models;
using Laneforge.Contracts.Sessions.Models;
using Laneforge.Contracts.Workspaces.Models;
using Laneforge.Git.Models.GitHub;
using Laneforge.Git.Models.Status;

namespace Laneforge.App.Mappers;

[EnumMap<AgentStatus, AgentSessionStatusContract>]
[EnumMap<AgentMediaKind, AgentMediaKindContract>]
[EnumMap<AgentMediaSourceContract, AgentMediaSources>]
[EnumMap<AttachmentDelivery, AgentAttachmentDeliveryContract>]
[EnumMap<AgentCostSource, CostSourceContract>]
[EnumMap<GitChangeKind, FileChangeKindContract>(FileChangeKindContract.Modified)]
[EnumMap<GitHubAvailability, GitHubAvailabilityContract>]
[EnumMap<PullRequestMergeMethodContract, GitHubMergeMethod>]
[EnumMap<GitHubPullRequestState, PullRequestStateContract>]
[EnumMap<GitHubChecks, PullRequestChecksContract>]
[EnumMap<GitHubReview, PullRequestReviewContract>]
[EnumMap<LiveMessageState, QueuedAgentMessageStateContract>]
[EnumMap<PendingInputAction, PendingInputActionContract>]
[EnumMap<PendingInputActionContract, PendingInputAction>]
[EnumMap<PendingInputDecision, PendingInputDecisionContract>]
[EnumMap<PendingInputDecisionContract, PendingInputDecision>]
[EnumMap<PendingInputKind, PendingInputKindContract>]
[EnumMap<PendingInputStatus, PendingInputStatusContract>]
[EnumMap<PendingInputStatusContract, PendingInputStatus>]
[EnumMap<SessionImportSkipReason, SessionImportSkipReasonContract>]
[EnumMap<UsageLimitState, UsageLimitStateContract>]
[EnumMap<UsageLimitWindowKind, UsageLimitWindowKindContract>]
internal static partial class Mapper;
