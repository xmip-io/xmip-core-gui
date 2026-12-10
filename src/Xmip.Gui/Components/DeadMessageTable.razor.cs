using Microsoft.AspNetCore.Components;
using Xmip.Gui.Surface;
using Xmip.Operate;
using Xmip.Surface;

namespace Xmip.Gui.Components;

// The DeadMessageTable component's code; the component itself is DeadMessageTable.razor.
public sealed partial class DeadMessageTable
{
    /// <summary>How many rows are drawn.</summary>
    public const int Shown = 200;

    /// <summary>The entries, already selected and ordered.</summary>
    [Parameter, EditorRequired]
    public IReadOnlyList<DeadMessageRecord> Records { get; set; } = [];

    /// <summary>What the view asked for them.</summary>
    [Parameter, EditorRequired]
    public DeadMessageQuery Query { get; set; } = new();

    /// <summary>The cluster a link carries, as every view's links do.</summary>
    [Parameter]
    public Carry? Carried { get; set; }

    /// <summary>The rows selected for the action bar, which the view
    /// holds.</summary>
    [Parameter, EditorRequired]
    public Selection Picked { get; set; } = new();

    /// <summary>Raised once the rows selected change, for the view to show
    /// the action bar on them.</summary>
    [Parameter]
    public EventCallback PickedChanged { get; set; }

    /// <summary>Where the work at a scope came from and went
    /// (<c>IOperatorSurface.FromTo</c>); none where the view has no surface
    /// to ask.</summary>
    [Parameter]
    public Func<string, FromTo>? PathOf { get; set; }

    // The rows drawn, which the head's selection selects.
    private IEnumerable<DeadMessageRecord> Drawn => Records.Take(Shown);

    // The Receive Location an entry was taken at, as the node publishes it:
    // beneath the node's first stage, receive.
    private static string LocationScope(DeadMessageRecord entry) =>
        ScopeTree.Join(
            [.. ScopeTree.Parts(entry.Node), ScopeTree.Stages[0], entry.ReceiveLocation]);

    // The columns shown and what each is headed, by DeadMessageQuery's words.
    private static readonly (string Column, string Heading)[] s_columns =
    [
        ("received", "received"), ("message", "message"), ("cluster", "cluster"),
        ("node", "node"), ("receive-location", "Receive Location"), ("declines", "declines"),
    ];

    private string Link(DeadMessageQuery query) => ScopeLink.DeadMessages(query, Carried);

    private string Sort(string column, string? order) =>
        Link(Query with { Sort = column, Order = order });

    private Task Pick(DeadMessageRecord entry, bool on)
    {
        Picked.Set(entry, on);
        return PickedChanged.InvokeAsync();
    }

    private Task PickAll(bool on)
    {
        Picked.SetAll(Drawn, on);
        return PickedChanged.InvokeAsync();
    }

    private static string ClusterOf(DeadMessageRecord entry) =>
        ScopeTree.Join([DeadMessageQuery.Cluster(entry)]);

    private static string Said(KeyValuePair<string, string> decline) =>
        $"{decline.Key}: {decline.Value}";
}
