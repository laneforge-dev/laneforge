using System.Collections.Frozen;

namespace Laneforge.Agents.Models.Events;

public static class AgentEventKinds
{
    private static readonly FrozenDictionary<Type, string> Kinds = AgentEventJsonContext.Default.AgentEvent.PolymorphismOptions!.DerivedTypes
        .ToFrozenDictionary(derived => derived.DerivedType, derived => (string)derived.TypeDiscriminator!);

    public static IReadOnlyCollection<string> All { get; } = [.. Kinds.Values];

    public static string Of(AgentEvent agentEvent) => Kinds[agentEvent.GetType()];
}
