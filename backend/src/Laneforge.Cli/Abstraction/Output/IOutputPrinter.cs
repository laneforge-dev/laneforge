namespace Laneforge.Cli.Abstraction.Output;

internal interface IOutputPrinter<in T>
{
    void Print(T output, TextWriter writer);
}
