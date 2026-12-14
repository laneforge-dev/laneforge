namespace Laneforge.Git.Abstraction.Parsing;

internal interface IGitParserFactory
{
    TParser Get<TParser>() where TParser : class;
}
