using Microsoft.AspNetCore.Components;
using Xmip.Gui.Surface;
using Xmip.Surface;

namespace Xmip.Gui.Components;

// The NodeGroups component's code; the component itself is NodeGroups.razor.
public sealed partial class NodeGroups<TRecord>
{
    /// <summary>The subscriptions shown.</summary>
    [Parameter, EditorRequired]
    public IReadOnlyList<TRecord> Records { get; set; } = [];

    /// <summary>Where the drill stands; a node there draws no groups.</summary>
    [Parameter]
    public string? Location { get; set; }

    /// <summary>The node a subscription is on.</summary>
    [Parameter, EditorRequired]
    public Func<TRecord, string> NodeOf { get; set; } = _ => string.Empty;

    /// <summary>Whether a subscription is paused.</summary>
    [Parameter, EditorRequired]
    public Func<TRecord, bool> Paused { get; set; } = _ => false;

    /// <summary>The view standing at a node.</summary>
    [Parameter, EditorRequired]
    public Func<string, string> At { get; set; } = _ => string.Empty;

    /// <summary>What a node's count is of, as in "3 subscription(s)".</summary>
    [Parameter]
    public string Noun { get; set; } = "subscription(s)";

    /// <summary>What the kind counts of a node's subscriptions.</summary>
    [Parameter, EditorRequired]
    public Func<IEnumerable<TRecord>, string> Figures { get; set; } = _ => string.Empty;

    /// <summary>The mood classes a node's group is painted with, for a kind
    /// that is never paused — a Dead Message Queue's entries; null paints
    /// Paused where any of the node's records is.</summary>
    [Parameter]
    public Func<IEnumerable<TRecord>, string>? Mood { get; set; }

    /// <summary>What a node's group says beside its dot, for a kind that is
    /// never paused; null says how many are paused.</summary>
    [Parameter]
    public Func<IEnumerable<TRecord>, string>? Evidence { get; set; }

    // The node groups drawn, grouped once each time the records change
    // rather than at every render.
    private IReadOnlyList<IGrouping<string, TRecord>> Groups { get; set; } = [];

    /// <inheritdoc />
    protected override void OnParametersSet()
    {
        Groups = Location is { Length: > 0 } at && ScopeTree.Node(at).Length > 0
            ? []
            : [.. Records.GroupBy(NodeOf, StringComparer.Ordinal)
                .OrderBy(group => group.Key, StringComparer.Ordinal)];
    }

    private string Painted(IGrouping<string, TRecord> node) =>
        Mood?.Invoke(node) ?? MoodClass.Paused(node.Any(Paused));

    private string Saying(IGrouping<string, TRecord> node) =>
        Evidence?.Invoke(node) ?? Said(node.Count(Paused));

    private static string Said(int paused) =>
        paused == 0 ? "none paused" : $"{paused} paused";
}
