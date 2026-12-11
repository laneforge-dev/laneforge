using System.Text.Json;
using System.Text.Json.Serialization;
using Laneforge.Contracts.Features.Agents.Endpoints.ChangeAgentMode;
using Laneforge.Contracts.Features.Agents.Endpoints.ContinueAgent;
using Laneforge.Contracts.Features.Agents.Endpoints.CreatePullRequest;
using Laneforge.Contracts.Features.Agents.Endpoints.SendAgentMessage;
using Laneforge.Contracts.Features.Agents.Endpoints.StartAgent;
using Laneforge.Contracts.Features.Attachments.Endpoints.UploadAttachment;
using Laneforge.Contracts.Features.Costs.Endpoints.UpdateBudgets;
using Laneforge.Contracts.Features.Costs.Models;
using Laneforge.Contracts.Features.Events.Models;
using Laneforge.Contracts.Features.Health.Endpoints.GetHealth;
using Laneforge.Contracts.Features.LiveSessions.Models;
using Laneforge.Contracts.Features.Media.Endpoints.GetAgentMedia;
using Laneforge.Contracts.Features.Media.Models;
using Laneforge.Contracts.Features.PendingInputs.Endpoints.AnswerPendingInput;
using Laneforge.Contracts.Features.Plugins.Endpoints.GetPlugins;
using Laneforge.Contracts.Features.Plugins.Endpoints.InstallPlugin;
using Laneforge.Contracts.Features.Plugins.Endpoints.RemovePlugin;
using Laneforge.Contracts.Features.PendingInputs.Models;
using Laneforge.Contracts.Features.Radar.Endpoints.GetLaneDiff;
using Laneforge.Contracts.Features.Radar.Endpoints.GetLaneFile;
using Laneforge.Contracts.Features.Radar.Endpoints.GetLaneHistory;
using Laneforge.Contracts.Features.Settings.Endpoints.GetAgentTools;
using Laneforge.Contracts.Features.Settings.Endpoints.UpdateSettings;
using Laneforge.Contracts.Features.Settings.Models;
using Laneforge.Contracts.Features.Share.Endpoints.ShareFile;
using Laneforge.Contracts.Features.Repositories.Endpoints.GetRepositories;
using Laneforge.Contracts.Features.Repositories.Endpoints.GetRepositoryBranches;
using Laneforge.Contracts.Features.Repositories.Endpoints.RegisterRepository;
using Laneforge.Contracts.Features.UsageLimits.Endpoints.GetUsageLimits;
using Laneforge.Contracts.Features.UsageLimits.Models;

namespace Laneforge.Host.Common.Infrastructure.Json;

[JsonSourceGenerationOptions(JsonSerializerDefaults.Web, UseStringEnumConverter = true)]
[JsonSerializable(typeof(GetHealthResponse))]
[JsonSerializable(typeof(IReadOnlyList<GetRepositoriesResponse>))]
[JsonSerializable(typeof(GetRepositoryBranchesResponse))]
[JsonSerializable(typeof(RegisterRepositoryRequest))]
[JsonSerializable(typeof(RegisterRepositoryResponse))]
[JsonSerializable(typeof(RadarSnapshotContract))]
[JsonSerializable(typeof(IReadOnlyList<LaneContract>))]
[JsonSerializable(typeof(GetLaneDiffResponse))]
[JsonSerializable(typeof(GetLaneFileResponse))]
[JsonSerializable(typeof(GetLaneHistoryResponse))]
[JsonSerializable(typeof(LaneRevisionFileContract))]
[JsonSerializable(typeof(SettingsContract))]
[JsonSerializable(typeof(UpdateSettingsRequest))]
[JsonSerializable(typeof(GetAgentToolsResponse))]
[JsonSerializable(typeof(ReadyEventContract))]
[JsonSerializable(typeof(StartAgentRequest))]
[JsonSerializable(typeof(SendAgentMessageRequest))]
[JsonSerializable(typeof(ContinueAgentRequest))]
[JsonSerializable(typeof(CreatePullRequestRequest))]
[JsonSerializable(typeof(CreatePullRequestResponse))]
[JsonSerializable(typeof(ChangeAgentModeRequest))]
[JsonSerializable(typeof(UploadAttachmentResponse))]
[JsonSerializable(typeof(AgentSessionContract))]
[JsonSerializable(typeof(IReadOnlyList<AgentSessionContract>))]
[JsonSerializable(typeof(AgentEventContract))]
[JsonSerializable(typeof(IReadOnlyList<AgentEventContract>))]
[JsonSerializable(typeof(AgentMediaContract))]
[JsonSerializable(typeof(AgentMessageUpdatedContract))]
[JsonSerializable(typeof(GetAgentMediaResponse))]
[JsonSerializable(typeof(ShareFileRequest))]
[JsonSerializable(typeof(ShareFileResponse))]
[JsonSerializable(typeof(CostSummaryContract))]
[JsonSerializable(typeof(BudgetSettingsContract))]
[JsonSerializable(typeof(BudgetStatusContract[]))]
[JsonSerializable(typeof(UpdateBudgetsRequest))]
[JsonSerializable(typeof(ClaudeHookInputContract))]
[JsonSerializable(typeof(ClaudeLauncherContract))]
[JsonSerializable(typeof(ClaudePendingInputHookContract))]
[JsonSerializable(typeof(ClaudeStopHookOutputContract))]
[JsonSerializable(typeof(CodexHookInputContract))]
[JsonSerializable(typeof(CodexStopHookOutputContract))]
[JsonSerializable(typeof(ClaudePreToolUseHookInputContract))]
[JsonSerializable(typeof(HookOutputContract))]
[JsonSerializable(typeof(DiscoveryFileContract))]
[JsonSerializable(typeof(PendingInputContract))]
[JsonSerializable(typeof(IReadOnlyList<PendingInputContract>))]
[JsonSerializable(typeof(AnswerPendingInputRequest))]
[JsonSerializable(typeof(GetUsageLimitsResponse))]
[JsonSerializable(typeof(UsageLimitsSnapshotContract))]
[JsonSerializable(typeof(GetPluginsResponse))]
[JsonSerializable(typeof(InstallPluginRequest))]
[JsonSerializable(typeof(RemovePluginRequest))]
[JsonSerializable(typeof(ProblemDetails))]
[JsonSerializable(typeof(string))]
[JsonSerializable(typeof(string[]))]
[JsonSerializable(typeof(Dictionary<string, string[]>))]
internal sealed partial class LaneforgeJsonContext : JsonSerializerContext;
