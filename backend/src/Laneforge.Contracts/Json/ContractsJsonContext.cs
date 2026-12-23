using System.Text.Json;
using System.Text.Json.Serialization;
using Laneforge.Contracts.AgentCatalog.Responses;
using Laneforge.Contracts.Attachments.Responses;
using Laneforge.Contracts.Common;
using Laneforge.Contracts.Costs.Models;
using Laneforge.Contracts.Costs.Responses;
using Laneforge.Contracts.Diagnostics.Responses;
using Laneforge.Contracts.Discovery;
using Laneforge.Contracts.Events;
using Laneforge.Contracts.Health.Responses;
using Laneforge.Contracts.Live.Models;
using Laneforge.Contracts.Media.Responses;
using Laneforge.Contracts.Sessions.Models;
using Laneforge.Contracts.Sessions.Requests;
using Laneforge.Contracts.Sessions.Responses;
using Laneforge.Contracts.Settings.Models;
using Laneforge.Contracts.Settings.Requests;
using Laneforge.Contracts.Tasks.Models;
using Laneforge.Contracts.Tasks.Requests;
using Laneforge.Contracts.Tasks.Responses;
using Laneforge.Contracts.Workspaces.Models;
using Laneforge.Contracts.Workspaces.Requests;
using Laneforge.Contracts.Workspaces.Responses;

namespace Laneforge.Contracts.Json;

[JsonSourceGenerationOptions(JsonSerializerDefaults.Web, UseStringEnumConverter = true)]
[JsonSerializable(typeof(ReadyEvent))]
[JsonSerializable(typeof(ResyncEvent))]
[JsonSerializable(typeof(DiscoveryFileContents))]
[JsonSerializable(typeof(GetHealthResponse))]
[JsonSerializable(typeof(GetMetricsResponse))]
[JsonSerializable(typeof(IReadOnlyDictionary<string, string[]>))]
[JsonSerializable(typeof(Dictionary<string, string[]>))]
[JsonSerializable(typeof(Dictionary<string, string>))]
[JsonSerializable(typeof(AgentSessionContract))]
[JsonSerializable(typeof(IReadOnlyList<AgentSessionContract>))]
[JsonSerializable(typeof(GetSessionsResponse))]
[JsonSerializable(typeof(AgentEventContract))]
[JsonSerializable(typeof(IReadOnlyList<AgentEventContract>))]
[JsonSerializable(typeof(PendingInputContract))]
[JsonSerializable(typeof(IReadOnlyList<PendingInputContract>))]
[JsonSerializable(typeof(StartSessionRequest))]
[JsonSerializable(typeof(SendAgentMessageRequest))]
[JsonSerializable(typeof(ContinueAgentRequest))]
[JsonSerializable(typeof(ChangeAgentModeRequest))]
[JsonSerializable(typeof(AnswerPendingInputRequest))]
[JsonSerializable(typeof(ImportSessionsRequest))]
[JsonSerializable(typeof(ScanSessionsResponse))]
[JsonSerializable(typeof(ImportSessionsResponse))]
[JsonSerializable(typeof(GetSessionImportDetailsResponse))]
[JsonSerializable(typeof(LauncherReport))]
[JsonSerializable(typeof(LauncherDecision))]
[JsonSerializable(typeof(AgentEventAdded))]
[JsonSerializable(typeof(AgentEventsAppended))]
[JsonSerializable(typeof(AgentSessionChanged))]
[JsonSerializable(typeof(AgentSessionDeleted))]
[JsonSerializable(typeof(PendingInputChanged))]
[JsonSerializable(typeof(QueuedMessageChanged))]
[JsonSerializable(typeof(RepositoryContract))]
[JsonSerializable(typeof(IReadOnlyList<RepositoryContract>))]
[JsonSerializable(typeof(RegisterRepositoryRequest))]
[JsonSerializable(typeof(InitializeRepositoryRequest))]
[JsonSerializable(typeof(GetRepositoryBranchesResponse))]
[JsonSerializable(typeof(DiscoverRepositoriesResponse))]
[JsonSerializable(typeof(LaneContract))]
[JsonSerializable(typeof(IReadOnlyList<LaneContract>))]
[JsonSerializable(typeof(CreateLaneRequest))]
[JsonSerializable(typeof(RenameLaneRequest))]
[JsonSerializable(typeof(GetAgentModelsResponse))]
[JsonSerializable(typeof(ChangeAgentModelRequest))]
[JsonSerializable(typeof(RadarSnapshotContract))]
[JsonSerializable(typeof(GetLaneDiffResponse))]
[JsonSerializable(typeof(GetLaneFileResponse))]
[JsonSerializable(typeof(GetLaneHistoryResponse))]
[JsonSerializable(typeof(LaneRevisionFileContract))]
[JsonSerializable(typeof(LaneGitStatusContract))]
[JsonSerializable(typeof(LaneGitResultContract))]
[JsonSerializable(typeof(FieldErrorContract[]))]
[JsonSerializable(typeof(CommitLaneChangesRequest))]
[JsonSerializable(typeof(DiscardLaneChangesRequest))]
[JsonSerializable(typeof(CreatePullRequestRequest))]
[JsonSerializable(typeof(CreatePullRequestResponse))]
[JsonSerializable(typeof(MergePullRequestRequest))]
[JsonSerializable(typeof(LanePullRequestStatusContract))]
[JsonSerializable(typeof(OpenLaneInEditorRequest))]
[JsonSerializable(typeof(RequestLaneDeletionRequest))]
[JsonSerializable(typeof(LaneDeletionResultContract))]
[JsonSerializable(typeof(LaneDeletionPreviewContract))]
[JsonSerializable(typeof(GetEditorsResponse))]
[JsonSerializable(typeof(RadarUpdated))]
[JsonSerializable(typeof(RepositoryAdded))]
[JsonSerializable(typeof(RepositoryRemoved))]
[JsonSerializable(typeof(GetLaneTokensResponse))]
[JsonSerializable(typeof(SettingsContract))]
[JsonSerializable(typeof(GetUsageLimitsResponse))]
[JsonSerializable(typeof(UsageLimitsUpdatedEvent))]
[JsonSerializable(typeof(AgentAvailabilityChangedEvent))]
[JsonSerializable(typeof(GetAgentCatalogResponse))]
[JsonSerializable(typeof(UpdateSettingsRequest))]
[JsonSerializable(typeof(SettingsChangedEvent))]
[JsonSerializable(typeof(AgentMediaUpdatedEvent))]
[JsonSerializable(typeof(UploadAttachmentResponse))]
[JsonSerializable(typeof(GetAgentMediaResponse))]
[JsonSerializable(typeof(TaskContract))]
[JsonSerializable(typeof(IReadOnlyList<TaskContract>))]
[JsonSerializable(typeof(TaskPageResponse))]
[JsonSerializable(typeof(TaskLabelContract))]
[JsonSerializable(typeof(IReadOnlyList<TaskLabelContract>))]
[JsonSerializable(typeof(CreateTaskRequest))]
[JsonSerializable(typeof(UpdateTaskRequest))]
[JsonSerializable(typeof(MoveTaskRequest))]
[JsonSerializable(typeof(TaskRevisionRequest))]
[JsonSerializable(typeof(LinkTaskLaneRequest))]
[JsonSerializable(typeof(CheckTaskItemRequest))]
[JsonSerializable(typeof(CreateTaskLabelRequest))]
[JsonSerializable(typeof(UpdateTaskLabelRequest))]
[JsonSerializable(typeof(UpdateAgentTaskRequest))]
[JsonSerializable(typeof(CreateAgentTaskRequest))]
[JsonSerializable(typeof(TaskPrefixRequest))]
[JsonSerializable(typeof(IReadOnlyList<RepositoryTaskPrefixContract>))]
[JsonSerializable(typeof(TaskUpdated))]
[JsonSerializable(typeof(TaskRemoved))]
[JsonSerializable(typeof(TaskAttachmentContract))]
[JsonSerializable(typeof(IReadOnlyList<TaskAttachmentContract>))]
[JsonSerializable(typeof(UploadTaskAttachmentResponse))]
[JsonSerializable(typeof(AttachAgentTaskFileRequest))]
[JsonSerializable(typeof(StartTaskLaneRequest))]
[JsonSerializable(typeof(StartTaskLaneResponse))]
[JsonSerializable(typeof(GitHubIssueContract))]
[JsonSerializable(typeof(IReadOnlyList<GitHubIssueContract>))]
[JsonSerializable(typeof(IReadOnlyList<Guid>))]
[JsonSerializable(typeof(ImportIssuesRequest))]
[JsonSerializable(typeof(LinkTaskIssueRequest))]
public sealed partial class ContractsJsonContext : JsonSerializerContext;
