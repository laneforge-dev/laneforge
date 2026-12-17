using System.Diagnostics.CodeAnalysis;
using Laneforge.Common.Abstraction.Errors;

namespace Laneforge.App.Mappers;

internal static partial class Mapper
{
    [return: NotNullIfNotNull(nameof(text))]
    public static DisplayTextContract? Map(DisplayText? text) => text is null ? null : new DisplayTextContract(text.Code, text.Text, text.Values);

    public static DisplayText MapText(Exception exception) =>
        exception is ILaneforgeException known
            ? new DisplayText(known.ErrorCode, exception.Message, known.Values)
            : new DisplayText(ErrorCodes.UnexpectedError, exception.Message, new ErrorValues { { ErrorValues.Detail, exception.Message } });
}
