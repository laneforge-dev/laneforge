using Laneforge.Migrations.Ef;

namespace Laneforge.Migrations.Abstraction.Ef;

internal interface IDotnetEf
{
    Task<DotnetEfResult> RunAsync(IReadOnlyList<string> arguments, CancellationToken cancellationToken);
}
