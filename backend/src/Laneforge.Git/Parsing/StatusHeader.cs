namespace Laneforge.Git.Parsing;

internal sealed class StatusHeader
{
    private static ReadOnlySpan<byte> BranchOid => "# branch.oid "u8;

    private static ReadOnlySpan<byte> BranchHead => "# branch.head "u8;

    private static ReadOnlySpan<byte> BranchUpstream => "# branch.upstream "u8;

    private static ReadOnlySpan<byte> BranchAheadBehind => "# branch.ab "u8;

    public string? Branch { get; private set; }

    public string? Head { get; private set; }

    public string? Upstream { get; private set; }

    public int Ahead { get; private set; }

    public int Behind { get; private set; }

    public void Accept(ReadOnlySpan<byte> entry)
    {
        if (entry.StartsWith(BranchOid))
        {
            var value = entry[BranchOid.Length..];
            Head = value.SequenceEqual("(initial)"u8) ? null : GitText.Decode(value);
        }
        else if (entry.StartsWith(BranchHead))
        {
            var value = entry[BranchHead.Length..];
            Branch = value.SequenceEqual("(detached)"u8) ? null : GitText.Decode(value);
        }
        else if (entry.StartsWith(BranchUpstream))
        {
            Upstream = GitText.Decode(entry[BranchUpstream.Length..]);
        }
        else if (entry.StartsWith(BranchAheadBehind))
        {
            var value = entry[BranchAheadBehind.Length..];
            var space = value.IndexOf((byte)' ');
            if (space > 1 && value.Length > space + 2
                && GitText.TryParseInt(value[1..space], out var ahead)
                && GitText.TryParseInt(value[(space + 2)..], out var behind))
            {
                Ahead = ahead;
                Behind = behind;
            }
        }
    }

    public GitUpstream? ToUpstream() => Upstream is null ? null : new GitUpstream(Upstream, new GitDivergence(Behind, Ahead));
}
