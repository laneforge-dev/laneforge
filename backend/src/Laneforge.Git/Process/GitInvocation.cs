namespace Laneforge.Git.Process;

internal readonly record struct GitInvocation(
    GitCommand Command,
    string WorkingDirectory,
    IReadOnlyList<string> Arguments,
    ReadOnlyMemory<byte> Input,
    GitExitCodes Accepted,
    GitRemoteTarget? Remote,
    long? OutputLimit = null)
{
    public bool UsesNetwork => Remote is not null;

    public static GitInvocation Of(GitCommand command, string workingDirectory, IReadOnlyList<string> arguments) =>
        new(command, workingDirectory, arguments, ReadOnlyMemory<byte>.Empty, GitExitCodes.Zero, null);

    public GitInvocation WithInput(ReadOnlyMemory<byte> input) => this with { Input = input };

    public GitInvocation Accepting(GitExitCodes accepted) => this with { Accepted = accepted };

    public GitInvocation Limiting(long outputBytes) => this with { OutputLimit = outputBytes };

    public GitInvocation Against(GitRemoteTarget remote) => this with { Remote = remote };
}
