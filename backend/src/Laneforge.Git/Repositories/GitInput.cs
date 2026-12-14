using System.Text;

namespace Laneforge.Git.Repositories;

internal static class GitInput
{
    public static IPooledBuffer<byte> Paths(IBufferPool pool, IReadOnlyList<string> paths)
    {
        var buffer = pool.Rent<byte>(EstimatedSize(paths));
        foreach (var path in paths)
        {
            Write(buffer, path.Replace('\\', '/'));
            Write(buffer, "\0");
        }

        return buffer;
    }

    public static IPooledBuffer<byte> Names(IBufferPool pool, IReadOnlyList<string> names) => Paths(pool, names);

    public static IPooledBuffer<byte> Objects(IBufferPool pool, string revision, IReadOnlyList<string> paths)
    {
        var buffer = pool.Rent<byte>(EstimatedSize(paths) + (paths.Count * (revision.Length + 1)));
        foreach (var path in paths)
        {
            Write(buffer, revision);
            Write(buffer, ":");
            Write(buffer, path.Replace('\\', '/'));
            Write(buffer, "\0");
        }

        return buffer;
    }

    public static IPooledBuffer<byte> Text(IBufferPool pool, string text)
    {
        var buffer = pool.Rent<byte>(Encoding.UTF8.GetMaxByteCount(text.Length) + 1);
        Write(buffer, text);
        Write(buffer, "\n");
        return buffer;
    }

    public static IPooledBuffer<byte> UpdateRefScript(IBufferPool pool, string branch, string pendingReference, string commit, bool createBranch, bool deletePending)
    {
        var buffer = pool.Rent<byte>(512);
        Write(buffer, "start\0");
        if (createBranch)
        {
            Write(buffer, $"create refs/heads/{branch}\0{commit}\0");
        }

        if (deletePending)
        {
            Write(buffer, $"delete {pendingReference}\0{commit}\0");
        }

        Write(buffer, "prepare\0");
        Write(buffer, "commit\0");
        return buffer;
    }

    private static int EstimatedSize(IReadOnlyList<string> paths)
    {
        var size = 0;
        foreach (var path in paths)
        {
            size += path.Length + 1;
        }

        return size;
    }

    private static void Write(IPooledBuffer<byte> buffer, string text)
    {
        var span = buffer.GetSpan(Encoding.UTF8.GetMaxByteCount(text.Length));
        var written = Encoding.UTF8.GetBytes(text, span);
        buffer.Advance(written);
    }
}
