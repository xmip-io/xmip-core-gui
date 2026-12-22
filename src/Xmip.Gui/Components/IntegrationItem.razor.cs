using Microsoft.AspNetCore.Components;
using Xmip.Surface;

namespace Xmip.Gui.Components;

public sealed partial class IntegrationItem
{
    [Parameter, EditorRequired]
    public required ReportComparison Model { get; set; }

    [Parameter, EditorRequired]
    public required Func<string, string> Link { get; set; }

    [Parameter, EditorRequired]
    public required IReadOnlySet<string> Expanded { get; set; }

    [Parameter, EditorRequired]
    public required IntegrationBranch Item { get; set; }

    [CascadingParameter]
    private TreeAddress Address { get; set; } = null!;

    private bool Open(string branch) => Address.Branch == branch && Address.Item == Item.Name;

    private IEnumerable<DependencyResource> Dependencies =>
        Model.Resources.Where(resource => resource.UsedBy.Contains(Item.Name));
}
