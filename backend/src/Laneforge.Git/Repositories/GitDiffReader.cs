namespace Laneforge.Git.Repositories;

internal static class GitDiffReader
{
    public static async Task<DiffFileBuilder> ReadAsync(GitContext context, GitDiffRange range, CancellationToken cancellationToken)
    {
        var parser = context.Services.Parsers.Get<DiffParser>();
        var builder = new DiffFileBuilder();
        var invocation = GitInvocation.Of(GitCommand.Diff, context.Path, GitArguments.Diff(range));
        await foreach (var line in context.Services.Process.ReadLinesAsync(invocation, cancellationToken))
        {
            using (line)
            {
                parser.Accept(line.WrittenSpan, builder);
            }
        }

        return builder;
    }
}
