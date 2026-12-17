using System.Text.Json.Serialization;
using Laneforge.Agents.Claude.Protocol.Agents;
using Laneforge.Agents.Claude.Protocol.Auth;
using Laneforge.Agents.Claude.Protocol.Hooks;
using Laneforge.Agents.Claude.Protocol.Launcher;
using Laneforge.Agents.Claude.Protocol.Plugins;

namespace Laneforge.Agents.Claude;

[JsonSourceGenerationOptions(DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(ClaudeAuthStatusJson))]
[JsonSerializable(typeof(ClaudeAgentEntry[]))]
[JsonSerializable(typeof(ClaudePluginEntry[]))]
[JsonSerializable(typeof(ClaudeHookPayloadJson))]
[JsonSerializable(typeof(ClaudeSessionFileJson))]
internal sealed partial class ClaudeToolsJsonContext : JsonSerializerContext;
