using System.Text.Json;
using System.Text.Json.Serialization;
using Laneforge.Contracts.Costs.Models;

namespace Laneforge.App.Costs.Budgets;

internal sealed class BudgetLimitActionJsonConverter : JsonConverter<BudgetLimitActionContract>
{
    public override BudgetLimitActionContract Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
        reader.TokenType == JsonTokenType.String && BudgetLimitActionContractText.TryParse(reader.ValueSpan, out var value)
            ? value
            : throw new JsonException("Unknown budget action.");

    public override void Write(Utf8JsonWriter writer, BudgetLimitActionContract value, JsonSerializerOptions options) =>
        writer.WriteStringValue(value.ToText());
}
