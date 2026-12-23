namespace Laneforge.Git.Models.History;

public sealed class GitFileContent(GitFileContentKind Kind, long Size, IPooledBuffer<byte>? Content) : IDisposable
{
    public GitFileContentKind Kind { get; } = Kind;
    public long Size { get; } = Size;
    public IPooledBuffer<byte>? Content { get; } = Content;
    public void Dispose() => Content?.Dispose();
}
