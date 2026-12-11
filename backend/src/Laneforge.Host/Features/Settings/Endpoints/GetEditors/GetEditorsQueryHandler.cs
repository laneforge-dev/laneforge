using Laneforge.Contracts.Features.Settings.Endpoints.GetEditors;
using Laneforge.Contracts.Features.Settings.Models;
using Laneforge.Host.Abstraction.Settings;

namespace Laneforge.Host.Features.Settings.Endpoints.GetEditors;

internal sealed class GetEditorsQueryHandler(IEditorCatalog catalog) : IQueryHandler<GetEditorsQuery, GetEditorsResponse>
{
    public ValueTask<GetEditorsResponse> Handle(GetEditorsQuery query, CancellationToken cancellationToken) =>
        ValueTask.FromResult(new GetEditorsResponse([.. catalog.Detect().Select(editor => new EditorContract(editor.Id, editor.Name))]));
}
