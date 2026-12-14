using System.Text.Json;

namespace Laneforge.Agents.Codex.AppServer;

internal readonly record struct CodexEnvelope(
    CodexEnvelopeKind Kind,
    long ResponseId,
    CodexRequestId? RequestId,
    CodexMethod Method,
    Range Body,
    int? ErrorCode)
{
    public static CodexEnvelope Read(ReadOnlySpan<byte> message)
    {
        var hasId = false;
        var hasMethod = false;
        var hasError = false;
        long responseId = 0;
        CodexRequestId? requestId = null;
        var method = CodexMethod.Unknown;
        var body = default(Range);
        int? errorCode = null;
        try
        {
            var reader = new Utf8JsonReader(message);
            if (!reader.Read() || reader.TokenType != JsonTokenType.StartObject)
            {
                return Invalid;
            }

            while (reader.Read() && reader.TokenType == JsonTokenType.PropertyName)
            {
                if (reader.ValueTextEquals("id"u8))
                {
                    reader.Read();
                    hasId = reader.TokenType is JsonTokenType.Number or JsonTokenType.String;
                    var start = (int)reader.TokenStartIndex;
                    if (reader.TokenType == JsonTokenType.Number && reader.TryGetInt64(out var number))
                    {
                        responseId = number;
                    }

                    requestId = CodexRequestId.From(message[start..(int)reader.BytesConsumed]);
                }
                else if (reader.ValueTextEquals("method"u8))
                {
                    reader.Read();
                    hasMethod = reader.TokenType == JsonTokenType.String;
                    method = hasMethod && !reader.ValueIsEscaped ? CodexMethods.Parse(reader.ValueSpan) : CodexMethod.Unknown;
                }
                else if (reader.ValueTextEquals("params"u8) || reader.ValueTextEquals("result"u8))
                {
                    reader.Read();
                    body = Slice(ref reader);
                }
                else if (reader.ValueTextEquals("error"u8))
                {
                    reader.Read();
                    hasError = reader.TokenType == JsonTokenType.StartObject;
                    var start = (int)reader.TokenStartIndex;
                    errorCode = hasError ? ReadCode(ref reader) : null;
                    if (!hasError)
                    {
                        reader.Skip();
                    }

                    body = start..(int)reader.BytesConsumed;
                }
                else
                {
                    reader.Read();
                    reader.Skip();
                }
            }
        }
        catch (JsonException)
        {
            return Invalid;
        }

        var kind = (hasMethod, hasId, hasError) switch
        {
            (true, true, _) => CodexEnvelopeKind.ServerRequest,
            (true, false, _) => CodexEnvelopeKind.Notification,
            (false, true, true) => CodexEnvelopeKind.ErrorResponse,
            (false, true, false) => CodexEnvelopeKind.Response,
            _ => CodexEnvelopeKind.Invalid
        };
        return new CodexEnvelope(kind, responseId, hasMethod && hasId ? requestId : null, method, body, errorCode);
    }

    private static CodexEnvelope Invalid => new(CodexEnvelopeKind.Invalid, 0, null, CodexMethod.Unknown, default, null);

    private static Range Slice(ref Utf8JsonReader reader)
    {
        var start = (int)reader.TokenStartIndex;
        reader.Skip();
        return start..(int)reader.BytesConsumed;
    }

    private static int? ReadCode(ref Utf8JsonReader reader)
    {
        int? code = null;
        var depth = reader.CurrentDepth;
        while (reader.Read() && !(reader.TokenType == JsonTokenType.EndObject && reader.CurrentDepth == depth))
        {
            if (reader.TokenType == JsonTokenType.PropertyName && reader.CurrentDepth == depth + 1 && reader.ValueTextEquals("code"u8))
            {
                reader.Read();
                if (reader.TokenType == JsonTokenType.Number && reader.TryGetInt32(out var value))
                {
                    code = value;
                }
                else
                {
                    reader.Skip();
                }
            }
            else if (reader.TokenType is JsonTokenType.StartObject or JsonTokenType.StartArray)
            {
                reader.Skip();
            }
        }

        return code;
    }
}
