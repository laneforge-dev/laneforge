using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;

namespace Laneforge.Host.Common.Infrastructure.Security;

[SingletonService]
internal sealed class ServerAddress(IServer server)
{
    public int Port
    {
        get
        {
            if (field != 0)
            {
                return field;
            }

            var address = server.Features.Get<IServerAddressesFeature>()?.Addresses.FirstOrDefault()
                          ?? throw new InvalidOperationException("The server has no address yet.");
            field = new Uri(address).Port;
            return field;
        }
    }

    public string ExpectedHost => $"127.0.0.1:{Port}";
}
