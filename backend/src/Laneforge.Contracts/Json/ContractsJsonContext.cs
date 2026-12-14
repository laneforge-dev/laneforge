using System.Text.Json;
using System.Text.Json.Serialization;
using Laneforge.Contracts.Discovery;
using Laneforge.Contracts.Events;
using Laneforge.Contracts.Features.Health.Endpoints.GetHealth;
using Laneforge.Contracts.Live.Models;
using Laneforge.Contracts.Sessions.Models;
using Laneforge.Contracts.Sessions.Requests;
using Laneforge.Contracts.Sessions.Responses;

namespace Laneforge.Contracts.Json;

[JsonSourceGenerationOptions(JsonSerializerDefaults.Web, UseStringEnumConverter = true)]
[JsonSerializable(typeof(ReadyEvent))]
[JsonSerializable(typeof(ResyncEvent))]
[JsonSerializable(typeof(DiscoveryFileContents))]
[JsonSerializable(typeof(GetHealthResponse))]
[JsonSerializable(typeof(IReadOnlyDictionary<string, string[]>))]
[JsonSerializable(typeof(Dictionary<string, string[]>))]
[JsonSerializable(typeof(AgentSessionContract))]
[JsonSerializable(typeof(IReadOnlyList<AgentSessionContract>))]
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
[JsonSerializable(typeof(BudgetReached))]
public sealed partial class ContractsJsonContext : JsonSerializerContext;
