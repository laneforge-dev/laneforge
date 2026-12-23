using Laneforge.App.Abstraction.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace Laneforge.Testing.Hosting;

public static class AppStateResetExtensions
{
    public static Task ResetStateAsync(this AppHarness harness, CancellationToken cancellationToken = default) =>
        harness.Services.GetRequiredService<IAppStateReset>().ResetAsync(cancellationToken);
}
