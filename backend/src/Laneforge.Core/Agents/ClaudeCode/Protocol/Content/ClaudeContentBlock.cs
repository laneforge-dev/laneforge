using System.Text.Json.Serialization;

namespace Laneforge.Core.Agents.ClaudeCode.Protocol.Content;

[JsonPolymorphic(TypeDiscriminatorPropertyName = "type", IgnoreUnrecognizedTypeDiscriminators = true)]
[JsonDerivedType(typeof(ClaudeTextBlock), "text")]
[JsonDerivedType(typeof(ClaudeThinkingBlock), "thinking")]
[JsonDerivedType(typeof(ClaudeToolUseBlock), "tool_use")]
[JsonDerivedType(typeof(ClaudeToolResultBlock), "tool_result")]
internal record ClaudeContentBlock;
