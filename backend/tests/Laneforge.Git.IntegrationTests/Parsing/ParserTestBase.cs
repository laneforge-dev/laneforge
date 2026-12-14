using System.Text;
using Laneforge.Git.Abstraction.Parsing;
using Laneforge.Git.Parsing;

namespace Laneforge.Git.IntegrationTests.Parsing;

public abstract class ParserTestBase : GitTestBase
{
    internal TResult Parse<TParser, TResult>(string output, int exitCode = 0)
        where TParser : class, IGitParser<TResult> =>
        Harness.Services.GetRequiredService<IGitParserFactory>().Get<TParser>().Parse(Encoding.UTF8.GetBytes(output), new GitParseContext(exitCode));

    protected string RealGit(params string[] arguments) => Repository.Git(null, ["-c", "core.quotepath=off", .. arguments]);
}
