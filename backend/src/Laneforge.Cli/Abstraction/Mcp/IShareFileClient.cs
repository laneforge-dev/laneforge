using Laneforge.Contracts.Features.Share.Endpoints.ShareFile;

namespace Laneforge.Cli.Abstraction.Mcp;

internal interface IShareFileClient
{
    Task<ShareFileResponse> ShareAsync(ShareFileRequest request, CancellationToken cancellationToken);
}
