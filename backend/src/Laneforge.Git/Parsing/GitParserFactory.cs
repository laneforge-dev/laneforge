namespace Laneforge.Git.Parsing;

[SingletonService(typeof(IGitParserFactory))]
internal sealed class GitParserFactory(IServiceProvider services) : IGitParserFactory
{
    public TParser Get<TParser>() where TParser : class => services.GetRequiredService<TParser>();
}
