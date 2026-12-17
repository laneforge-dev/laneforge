using System.Text;
using Laneforge.App.IntegrationTests.Support;
using Laneforge.App.Workspaces.Lanes.Files;
using Laneforge.Testing.Fakes;
using Laneforge.Testing.Git;
using Laneforge.Testing.Hosting;
using Microsoft.Extensions.DependencyInjection;

namespace Laneforge.App.IntegrationTests.Workspaces.Lanes.Files;

public sealed class GetLaneFileTests : IAsyncLifetime
{
    private readonly CountingBufferPool _pool = new();
    private readonly GitTestRepository _repository = GitTestRepository.Create();
    private readonly AppHarness _harness;

    public GetLaneFileTests() => _harness = AppHarness.Create().WithRealGit().WithBufferPool(_pool).Build();

    private LaneContentReader Reader => _harness.Services.GetRequiredService<LaneContentReader>();

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    public ValueTask InitializeAsync() => _harness.InitializeAsync();

    public async ValueTask DisposeAsync()
    {
        await _harness.DisposeAsync();
        _repository.Dispose();
    }

    [Fact]
    public async Task A_too_large_worktree_file_is_never_read()
    {
        var path = Path.Combine(_repository.Path, "huge.bin");
        await using (var stream = File.Create(path))
        {
            stream.SetLength(50L * 1024 * 1024);
        }

        var file = await Reader.ReadWorktreeAsync(_repository.Path, "huge.bin", Token);

        file!.IsTooLarge.Should().BeTrue();
        file.Text.Should().BeNull();
        _pool.TotalRented.Should().Be(0);
    }

    [Fact]
    public async Task A_binary_worktree_file_is_detected_from_the_first_block()
    {
        var bytes = new byte[LaneFileContent.MaximumLength];
        bytes.AsSpan().Fill((byte)'a');
        bytes[10] = 0;
        await File.WriteAllBytesAsync(Path.Combine(_repository.Path, "image.bin"), bytes, Token);

        var file = await Reader.ReadWorktreeAsync(_repository.Path, "image.bin", Token);

        file!.IsBinary.Should().BeTrue();
        file.Text.Should().BeNull();
        _pool.TotalRented.Should().Be(1);
        _pool.Outstanding.Should().Be(0);
    }

    [Theory]
    [InlineData(10)]
    [InlineData(LaneFileContent.BinaryProbeLength)]
    [InlineData(LaneFileContent.BinaryProbeLength + 1)]
    [InlineData(3 * 1024 * 1024 / 2)]
    public async Task A_text_worktree_file_is_decoded_once_from_the_pooled_buffer(int length)
    {
        var text = new string((char)0x78, length - 1) + "\n";
        await File.WriteAllTextAsync(Path.Combine(_repository.Path, "notes.txt"), text, new UTF8Encoding(false), Token);

        var file = await Reader.ReadWorktreeAsync(_repository.Path, "notes.txt", Token);

        file!.Text.Should().Be(text);
        file.IsBinary.Should().BeFalse();
        file.IsTooLarge.Should().BeFalse();
        _pool.Outstanding.Should().Be(0);
    }

    [Fact]
    public async Task A_nul_byte_after_the_first_block_keeps_the_file_text()
    {
        var bytes = Encoding.UTF8.GetBytes(new string('a', LaneFileContent.BinaryProbeLength + 100));
        bytes[^1] = 0;
        await File.WriteAllBytesAsync(Path.Combine(_repository.Path, "late.txt"), bytes, Token);

        var file = await Reader.ReadWorktreeAsync(_repository.Path, "late.txt", Token);

        file!.IsBinary.Should().BeFalse();
        file.Text.Should().HaveLength(bytes.Length);
    }

    [Fact]
    public async Task The_revision_path_reports_too_large_and_binary_from_git()
    {
        await File.WriteAllBytesAsync(Path.Combine(_repository.Path, "big.txt"), Encoding.UTF8.GetBytes(new string('b', LaneFileContent.MaximumLength + 1)), Token);
        await File.WriteAllBytesAsync(Path.Combine(_repository.Path, "blob.bin"), [1, 0, 2], Token);
        _repository.CommitAll("files");
        var head = _repository.Head();

        var big = await Reader.ReadCommitAsync(_repository.Path, head, "big.txt", Token);
        var blob = await Reader.ReadCommitAsync(_repository.Path, head, "blob.bin", Token);

        big!.IsTooLarge.Should().BeTrue();
        blob!.IsBinary.Should().BeTrue();
    }
}
