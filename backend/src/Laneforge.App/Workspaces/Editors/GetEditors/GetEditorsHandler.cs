using Laneforge.Contracts.Workspaces.Models;
using Laneforge.Contracts.Workspaces.Responses;
using Mediator;

namespace Laneforge.App.Workspaces.Editors.GetEditors;

internal sealed class GetEditorsHandler(EditorCatalog catalog) : IQueryHandler<GetEditorsQuery, GetEditorsResponse>
{
    public async ValueTask<GetEditorsResponse> Handle(GetEditorsQuery query, CancellationToken cancellationToken)
    {
        var detected = await catalog.DetectAsync(cancellationToken);
        var editors = new EditorContract[detected.Count];
        for (var index = 0; index < editors.Length; index++)
        {
            editors[index] = new EditorContract(detected[index].Id, detected[index].Name);
        }

        return new GetEditorsResponse(editors);
    }
}
