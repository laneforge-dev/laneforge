using Laneforge.Contracts.Features.Share.Endpoints.ShareFile;

namespace Laneforge.Host.Features.Share.Endpoints.ShareFile;

internal sealed record ShareFileCommand(ShareFileRequest Request) : ICommand<ShareFileResponse>;
