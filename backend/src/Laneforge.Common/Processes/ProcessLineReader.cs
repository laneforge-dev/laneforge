using System.Buffers;

namespace Laneforge.Common.Processes;

internal static class ProcessLineReader
{
    public static bool TryReadLine(
        ref ReadOnlySequence<byte> buffer,
        int maxLineBytes,
        out ReadOnlySequence<byte> line,
        string executable = "process")
    {
        var reader = new SequenceReader<byte>(buffer);
        if (reader.TryReadTo(out line, (byte)'\n', advancePastDelimiter: true))
        {
            if (line.Length > maxLineBytes)
            {
                throw new ProcessLineTooLongException(executable, maxLineBytes);
            }

            if (!line.IsEmpty && line.Slice(line.Length - 1, 1).FirstSpan[0] == (byte)'\r')
            {
                line = line.Slice(0, line.Length - 1);
            }

            buffer = buffer.Slice(reader.Position);
            return true;
        }

        if (buffer.Length > maxLineBytes)
        {
            throw new ProcessLineTooLongException(executable, maxLineBytes);
        }

        line = default;
        return false;
    }
}
