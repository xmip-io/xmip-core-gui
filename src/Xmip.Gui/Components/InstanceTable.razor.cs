using System.Globalization;
using Microsoft.AspNetCore.Components;
using Xmip.Operate;

namespace Xmip.Gui.Components;

// The InstanceTable component's code; the component itself is InstanceTable.razor.
public sealed partial class InstanceTable
{
    /// <summary>What the column of headings is, as its tooltip says.</summary>
    public const string InstanceSaid =
        "Each Instance by its complete Xmip URI: the cluster, the node that runs its "
        + "Definition, a Location's Port, the Definition by its kind and name, then its "
        + "identifier. Each step is a link to what lies at and beneath it; the identifier "
        + "opens the Instance with its values and its history of Messages.";

    /// <summary>What the path column is, as its tooltip says.</summary>
    public const string PathSaid =
        "Where its Messages went: each step one took — received at a Receive Location, "
        + "work-processed by a Work Process, sent by a Send Port through the Send Location that "
        + "sent it after any failover — by the node that took it, oldest first; each step in "
        + "words as its tooltip.";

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

    /// <summary>Where a step of an Instance's URI goes: the view's link to
    /// the Instance for its last step, the view standing at any other.</summary>
    [Parameter, EditorRequired]
    public Func<WorkProcessInstanceRecord, UriStepRecord, string> Drilled { get; set; } =
        (_, _) => string.Empty;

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

    // A time to the tick, as its tooltip says it; an opened Instance's path
    // says its steps' times so too (InstanceDetail).
    internal static string Exact(DateTimeOffset at) =>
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
