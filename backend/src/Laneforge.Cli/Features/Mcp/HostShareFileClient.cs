using Laneforge.Cli.Abstraction.Mcp;
using Laneforge.Contracts.Common;
using Laneforge.Contracts.Features.Share.Endpoints.ShareFile;

namespace Laneforge.Cli.Features.Mcp;

[SingletonService(typeof(IShareFileClient))]
internal sealed class HostShareFileClient(HostClient host) : IShareFileClient
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(60);

    public Task<ShareFileResponse> ShareAsync(ShareFileRequest request, CancellationToken cancellationToken) =>
        host.PostAsync(
            ApiRoutes.Hooks.ShareFile,
            request,
            CliJsonContext.Default.ShareFileRequest,
            CliJsonContext.Default.ShareFileResponse,
            Timeout,
            cancellationToken);
}
