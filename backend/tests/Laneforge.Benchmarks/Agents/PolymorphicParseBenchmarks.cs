using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using BenchmarkDotNet.Attributes;
using Laneforge.Agents.Claude.Parsing;
using Laneforge.Agents.Codex.Parsing;

namespace Laneforge.Benchmarks.Agents;

[NewInIssue(91)]
[Scenario(
    "Polymorphic transcript parse",
    "JsonSerializer.Deserialize of ClaudeTranscriptEntry / CodexRolloutLine (AllowOutOfOrderMetadataProperties) versus a Utf8JsonReader type pre-pass",
    91,
    "69/91-z2-performance",
    "every line of `observed/claude-20mb.jsonl` and `observed/codex-20mb.jsonl` (20 MiB each); `TypeFirst` is the fixture as generated, `TypeLast` moves the `type` property to the end of each line the way real Claude transcripts order it")]
public class PolymorphicParseBenchmarks : BenchmarkBase
{
    private static readonly byte[] TypeProperty = "type"u8.ToArray();

    private byte[][] _lines = [];
    private JsonTypeInfo _root = null!;
    private byte[][] _discriminators = [];
    private JsonTypeInfo[] _derived = [];

    [Params("claude-20mb.jsonl", "codex-20mb.jsonl")]
    public string Fixture { get; set; } = "";

    [Params("TypeFirst", "TypeLast")]
    public string Order { get; set; } = "";

    [GlobalSetup]
    public void Setup()
    {
        var lines = BenchmarkFixtures.Lines($"observed/{Fixture}");
        _lines = Order == "TypeLast" ? [.. lines.Select(MoveTypeToEnd)] : lines;
        _root = Fixture.StartsWith("claude", StringComparison.Ordinal)
            ? ClaudeJsonContext.Default.ClaudeTranscriptEntry
            : CodexJsonContext.Default.CodexRolloutLine;
        var derived = _root.PolymorphismOptions!.DerivedTypes;
        _discriminators = [.. derived.Select(type => Encoding.UTF8.GetBytes((string)type.TypeDiscriminator!))];
        _derived = [.. derived.Select(type => _root.Options.GetTypeInfo(type.DerivedType))];
    }

    [Benchmark(Baseline = true)]
    public int OutOfOrderAllowed()
    {
        var parsed = 0;
        foreach (var line in _lines)
        {
            if (JsonSerializer.Deserialize(line, _root) is not null)
            {
                parsed++;
            }
        }

        return parsed;
    }

    [Benchmark]
    public int TypePrePassThenDeserialize()
    {
        var parsed = 0;
        foreach (var line in _lines)
        {
            var kind = FindKind(line);
            if (kind >= 0 && JsonSerializer.Deserialize(line, _derived[kind]) is not null)
            {
                parsed++;
            }
        }

        return parsed;
    }

    private int FindKind(byte[] line)
    {
        var reader = new Utf8JsonReader(line);
        if (!reader.Read() || reader.TokenType != JsonTokenType.StartObject)
        {
            return -1;
        }

        while (reader.Read() && reader.TokenType == JsonTokenType.PropertyName)
        {
            var isType = reader.ValueTextEquals(TypeProperty);
            reader.Read();
            if (isType)
            {
                return reader.TokenType == JsonTokenType.String ? IndexOf(ref reader) : -1;
            }

            reader.Skip();
        }

        return -1;
    }

    private int IndexOf(ref Utf8JsonReader reader)
    {
        for (var index = 0; index < _discriminators.Length; index++)
        {
            if (reader.ValueTextEquals(_discriminators[index]))
            {
                return index;
            }
        }

        return -1;
    }

    private static byte[] MoveTypeToEnd(byte[] line)
    {
        var reader = new Utf8JsonReader(line);
        reader.Read();
        reader.Read();
        if (!reader.ValueTextEquals(TypeProperty))
        {
            return line;
        }

        var start = (int)reader.TokenStartIndex;
        reader.Read();
        var end = (int)reader.BytesConsumed;
        var property = line.AsSpan(start, end - start);
        var rest = line.AsSpan(end + 1, line.Length - end - 2);
        return [.. line.AsSpan(0, start), .. rest, (byte)',', .. property, (byte)'}'];
    }
}
