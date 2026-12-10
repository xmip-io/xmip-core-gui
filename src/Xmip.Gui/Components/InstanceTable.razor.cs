using System.Globalization;
using Microsoft.AspNetCore.Components;
using Xmip.Operate;

namespace Xmip.Gui.Components;

// The InstanceTable component's code; the component itself is InstanceTable.razor.
public sealed partial class InstanceTable
{
    /// <summary>What the column of headings is, as its tooltip says.</summary>
    public const string InstanceSaid =
        "Each Instance by its kind, the name of the Definition it runs and its identifier; "
        + "open one for its values and its history of Messages.";

    /// <summary>What the node column is, as its tooltip says.</summary>
    public const string NodeSaid = "The node that runs its Work Process.";

    /// <summary>What a duration is, as its tooltip says.</summary>
    public const string DurationSaid =
        "How long it ran: from when it started to when it stopped — completed, failed or "
        + "dismissed — or to now while it runs or waits.";

    /// <summary>What a sortable head does, as the tooltip of its link
    /// says.</summary>
    public const string SortSaid = "Sort by this column; again, the other way.";

    /// <summary>The columns that sort, each by the query's word, its heading
    /// and what it is; the first is the headings'.</summary>
    public static readonly (string Column, string Heading, string Said)[] Sortable =
    [
        ("name", "instance", InstanceSaid),
        ("state", "state", "Running, waiting, failed, dismissed or completed."),
        ("started", "started (UTC)", "When it started: the time of the Message that started it."),
        ("duration", "duration", DurationSaid),
    ];

    /// <summary>The Instances, in the order shown.</summary>
    [Parameter, EditorRequired]
    public IReadOnlyList<WorkProcessInstanceRecord> Instances { get; set; } = [];

    /// <summary>Where an Instance opens: the view's link to it.</summary>
    [Parameter, EditorRequired]
    public Func<WorkProcessInstanceRecord, string> Opened { get; set; } = _ => string.Empty;

    /// <summary>The column the Instances are ordered by, and whether greatest
    /// first: the runtime's answer.</summary>
    [Parameter]
    public (string Column, bool Descending) Sorted { get; set; } = ("started", true);

    /// <summary>The view's address ordering by a column, in an order or, null,
    /// the column's own.</summary>
    [Parameter, EditorRequired]
    public Func<string, string?, string> Sort { get; set; } = (_, _) => string.Empty;

    /// <summary>Name and value pairs as one cell: <c>name value, name
    /// value</c>.</summary>
    public static string Pairs(IEnumerable<KeyValuePair<string, string>> pairs)
    {
        return string.Join(", ", pairs.Select(pair => $"{pair.Key} {pair.Value}"));
    }

    // A time to the tick, as its tooltip says it.
    private static string Exact(DateTimeOffset at) =>
        at.ToString("o", CultureInfo.InvariantCulture);

    private bool IsSorted(string column) =>
        string.Equals(Sorted.Column, column, StringComparison.Ordinal);

    // The column sorted already turns the other way; another starts in its
    // own direction, the runtime's.
    private string Link(string column) =>
        Sort(column, IsSorted(column) ? Sorted.Descending ? "ascending" : "descending" : null);

    private string AriaSort(string column) =>
        IsSorted(column) ? Sorted.Descending ? "descending" : "ascending" : "none";

    private string Arrow(string column) =>
        IsSorted(column) ? Sorted.Descending ? " ↓" : " ↑" : string.Empty;
}
