using System.Text.Json.Serialization;

namespace Laneforge.Core.Agents.Codex.Protocol.Items;

[JsonPolymorphic(TypeDiscriminatorPropertyName = "type", IgnoreUnrecognizedTypeDiscriminators = true)]
[JsonDerivedType(typeof(AgentMessageItem), "agentMessage")]
[JsonDerivedType(typeof(UserMessageItem), "userMessage")]
[JsonDerivedType(typeof(ReasoningItem), "reasoning")]
[JsonDerivedType(typeof(CommandExecutionItem), "commandExecution")]
[JsonDerivedType(typeof(FileChangeItem), "fileChange")]
[JsonDerivedType(typeof(McpToolCallItem), "mcpToolCall")]
[JsonDerivedType(typeof(DynamicToolCallItem), "dynamicToolCall")]
[JsonDerivedType(typeof(WebSearchItem), "webSearch")]
[JsonDerivedType(typeof(ImageViewItem), "imageView")]
[JsonDerivedType(typeof(ImageGenerationItem), "imageGeneration")]
internal record CodexThreadItem
{
    [JsonPropertyName("id")]
    public string? Id { get; init; }
}
