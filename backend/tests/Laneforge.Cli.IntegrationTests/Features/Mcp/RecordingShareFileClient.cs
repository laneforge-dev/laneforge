using Laneforge.Cli.Abstraction.Mcp;
using Laneforge.Contracts.Features.Share.Endpoints.ShareFile;

namespace Laneforge.Cli.IntegrationTests.Features.Mcp;

internal sealed class RecordingShareFileClient(Func<ShareFileRequest, ShareFileResponse> share) : IShareFileClient
{
    public List<ShareFileRequest> Requests { get; } = [];

    public Task<ShareFileResponse> ShareAsync(ShareFileRequest request, CancellationToken cancellationToken)
    {
        Requests.Add(request);
        return Task.FromResult(share(request));
    }
}
