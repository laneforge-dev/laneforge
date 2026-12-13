using System.Text.Json.Serialization;

namespace Laneforge.Core.Agents.Claude.Protocol.Requests;

[JsonPolymorphic(TypeDiscriminatorPropertyName = "type")]
[JsonDerivedType(typeof(ClaudeInputTextBlock), "text")]
[JsonDerivedType(typeof(ClaudeInputImageBlock), "image")]
[JsonDerivedType(typeof(ClaudeInputDocumentBlock), "document")]
internal abstract record ClaudeInputBlock;
