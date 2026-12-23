using System.Buffers;
using Laneforge.Common.Abstraction.Memory;
using Microsoft.Extensions.DependencyInjection;

namespace Laneforge.Common.UnitTests.Memory;

public sealed class BufferPoolTests
{
    [Fact]
    public void Buffer_grows_and_preserves_content()
    {
        using var provider = new ServiceCollection().AddCommon().BuildServiceProvider();
        var pool = provider.GetRequiredService<IBufferPool>();
        using var buffer = pool.Rent<byte>(1);

        buffer.Append("hello"u8);
        buffer.Truncate(4);
        buffer.Append("!"u8);

        buffer.WrittenSpan.ToArray().Should().Equal("hell!"u8.ToArray());
    }

    [Fact]
    public void Copy_combines_sequence_segments()
    {
        using var provider = new ServiceCollection().AddCommon().BuildServiceProvider();
        var pool = provider.GetRequiredService<IBufferPool>();
        var first = new TestSequenceSegment("ab"u8.ToArray());
        var last = first.Append("cd"u8.ToArray());
        var sequence = new ReadOnlySequence<byte>(first, 0, last, last.Memory.Length);

        using var buffer = pool.Copy(sequence);

        buffer.WrittenSpan.ToArray().Should().Equal("abcd"u8.ToArray());
    }

    [Fact]
    public void Clear_resets_content_and_dispose_is_safe_once()
    {
        using var provider = new ServiceCollection().AddCommon().BuildServiceProvider();
        var buffer = provider.GetRequiredService<IBufferPool>().Rent<byte>();
        buffer.Append("content"u8);

        buffer.Clear();
        buffer.Length.Should().Be(0);
        buffer.Dispose();
        buffer.Dispose();

        var action = () => _ = buffer.Length;
        action.Should().Throw<ObjectDisposedException>();
    }

    [Fact]
    public async Task Buffer_memory_can_be_written_to_an_asynchronous_file()
    {
        using var provider = new ServiceCollection().AddCommon().BuildServiceProvider();
        using var buffer = provider.GetRequiredService<IBufferPool>().Rent<byte>(16);
        buffer.Append("pinned"u8);
        var path = Path.Combine(Path.GetTempPath(), $"laneforge-pin-{Guid.NewGuid():N}.bin");
        try
        {
            await using (var file = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None, 1, FileOptions.Asynchronous))
            {
                await file.WriteAsync(buffer.Written, TestContext.Current.CancellationToken);
            }

            (await File.ReadAllBytesAsync(path, TestContext.Current.CancellationToken)).Should().Equal("pinned"u8.ToArray());
        }
        finally
        {
            File.Delete(path);
        }
    }
}
