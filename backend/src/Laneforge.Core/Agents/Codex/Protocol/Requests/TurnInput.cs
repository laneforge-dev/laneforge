using System.Text.Json.Serialization;

namespace Laneforge.Core.Agents.Codex.Protocol.Requests;

[JsonPolymorphic(TypeDiscriminatorPropertyName = "type")]
[JsonDerivedType(typeof(TurnInputText), "text")]
[JsonDerivedType(typeof(TurnInputLocalImage), "localImage")]
internal abstract record TurnInput;
