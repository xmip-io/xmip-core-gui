using Microsoft.AspNetCore.Components;
using Xmip.Surface;

namespace Xmip.Gui.Components;

public sealed partial class DependencyTree
{
    [Parameter, EditorRequired]
    public required ReportComparison Model { get; set; }

    [Parameter, EditorRequired]
    public required Func<string, string> Link { get; set; }

    [Parameter]
    public string? Selected { get; set; }

    [Parameter, EditorRequired]
    public required TreeAddress Address { get; set; }

    private readonly HashSet<string> _expanded = [];

    protected override void OnParametersSet()
    {
        _expanded.Clear();
        string? name = Address.Branch is "requires" or "consumers" ? Address.Item : Selected;
        while (name is not null && _expanded.Add(name))
        {
            name = Model.Integrations.FirstOrDefault(item => item.Name == name)?.Parent;
        }
    }

    private IEnumerable<DependencyResource> Dependencies =>
        Model.Resources.Where(resource => resource.UsedBy.Count > 0);

    private IEnumerable<DependencyResource> OnNode(string node) =>
        Model.Resources.Where(resource => resource.Placements.Any(item => item.Node == node));
}
