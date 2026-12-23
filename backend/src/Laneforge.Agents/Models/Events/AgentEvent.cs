using System.Text.Json.Serialization;

namespace Laneforge.Agents.Models.Events;

[JsonPolymorphic(TypeDiscriminatorPropertyName = "kind")]
[JsonDerivedType(typeof(PromptSent), "prompt")]
[JsonDerivedType(typeof(TextReceived), "text")]
[JsonDerivedType(typeof(ThinkingReceived), "thinking")]
[JsonDerivedType(typeof(ToolStarted), "toolUse")]
[JsonDerivedType(typeof(ToolFinished), "toolResult")]
[JsonDerivedType(typeof(FileChanged), "fileChange")]
[JsonDerivedType(typeof(StatusChanged), "status")]
[JsonDerivedType(typeof(UsageReported), "usage")]
[JsonDerivedType(typeof(ErrorRaised), "error")]
[JsonDerivedType(typeof(RetryScheduled), "retry")]
[JsonDerivedType(typeof(InputRequested), "inputRequested")]
[JsonDerivedType(typeof(InputClosed), "inputClosed")]
[JsonDerivedType(typeof(UsageLimitsReported), "usageLimits")]
[JsonDerivedType(typeof(SessionCleared), "cleared")]
[JsonDerivedType(typeof(ModeChanged), "modeChanged")]
[JsonDerivedType(typeof(TurnInterrupted), "interrupted")]
public abstract record AgentEvent;
