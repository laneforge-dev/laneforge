using System.Text.Json.Serialization;
using Laneforge.Agents.Claude.Protocol.Content;
using Laneforge.Agents.Claude.Protocol.Permissions;
using Laneforge.Agents.Claude.Protocol.Stream;
using Laneforge.Agents.Claude.Protocol.Transcript;

namespace Laneforge.Agents.Claude.Parsing;

[JsonSourceGenerationOptions(
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    AllowOutOfOrderMetadataProperties = true)]
[JsonSerializable(typeof(ClaudeStreamMessage))]
[JsonSerializable(typeof(ClaudeTranscriptEntry))]
[JsonSerializable(typeof(IReadOnlyList<ClaudeContentBlock>))]
[JsonSerializable(typeof(IReadOnlyList<ClaudeToolResultPart>))]
[JsonSerializable(typeof(ClaudeFileToolInput))]
[JsonSerializable(typeof(ClaudePermissionToolInput))]
internal sealed partial class ClaudeJsonContext : JsonSerializerContext;
