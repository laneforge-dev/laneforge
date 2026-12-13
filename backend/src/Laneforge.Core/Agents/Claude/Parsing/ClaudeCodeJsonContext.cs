using System.Text.Json.Serialization;
using Laneforge.Core.Agents.Claude.Protocol.Content;
using Laneforge.Core.Agents.Claude.Protocol.Permissions;
using Laneforge.Core.Agents.Claude.Protocol.Requests;
using Laneforge.Core.Agents.Claude.Protocol.Stream;
using Laneforge.Core.Agents.Claude.Protocol.Transcript;

namespace Laneforge.Core.Agents.Json;

[JsonSourceGenerationOptions(
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    AllowOutOfOrderMetadataProperties = true)]
[JsonSerializable(typeof(ClaudeStreamMessage))]
[JsonSerializable(typeof(ClaudeTranscriptEntry))]
[JsonSerializable(typeof(IReadOnlyList<ClaudeContentBlock>))]
[JsonSerializable(typeof(IReadOnlyList<ClaudeToolResultPart>))]
[JsonSerializable(typeof(ClaudeFileToolInput))]
[JsonSerializable(typeof(ClaudeUserInput))]
[JsonSerializable(typeof(ClaudeUserBlocksInput))]
[JsonSerializable(typeof(ClaudeControlRequest))]
[JsonSerializable(typeof(ClaudeControlResponse))]
[JsonSerializable(typeof(ClaudePermissionToolInput))]
internal sealed partial class ClaudeCodeJsonContext : JsonSerializerContext;
