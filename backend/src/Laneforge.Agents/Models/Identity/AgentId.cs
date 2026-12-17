namespace Laneforge.Agents.Models.Identity;

[TextValue]
public readonly record struct AgentId(string Value)
{
    public override string ToString() => Value;
}
