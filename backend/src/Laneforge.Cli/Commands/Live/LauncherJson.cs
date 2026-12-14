using System.Buffers;
using System.Text.Json;
using Laneforge.Agents.Models.Launcher;

namespace Laneforge.Cli.Commands.Live;

internal static class LauncherJson
{
    public static void WriteReport(AgentLaunchReport report, IBufferWriter<byte> output)
    {
        using var writer = new Utf8JsonWriter(output);
        writer.WriteStartObject();
        writer.WriteString("agent"u8, report.Agent.Value);
        writer.WriteString("externalSessionId"u8, report.ExternalSessionId);
        writer.WriteString("launchId"u8, report.LaunchId);
        writer.WriteNumber("processId"u8, report.ProcessId);
        writer.WriteString("phase"u8, report.Phase.ToUtf8());
        writer.WriteEndObject();
    }

    public static bool TryReadDecision(ReadOnlySpan<byte> json, out AgentLaunchDecision decision)
    {
        decision = AgentLaunchDecision.Run;
        try
        {
            var reader = new Utf8JsonReader(json);
            if (!reader.Read() || reader.TokenType != JsonTokenType.StartObject)
            {
                return false;
            }

            while (reader.Read() && reader.TokenType == JsonTokenType.PropertyName)
            {
                var isDecision = reader.ValueTextEquals("decision"u8);
                reader.Read();
                if (isDecision && reader.TokenType == JsonTokenType.String)
                {
                    return AgentLaunchDecisionText.TryParse(reader.HasValueSequence ? reader.ValueSequence.ToArray() : reader.ValueSpan, out decision);
                }

                reader.Skip();
            }

            return false;
        }
        catch (JsonException)
        {
            return false;
        }
    }
}
