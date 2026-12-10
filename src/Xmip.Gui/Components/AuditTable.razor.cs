using Microsoft.AspNetCore.Components;
using Xmip.Gui.Pages;
using Xmip.Gui.Surface;
using Xmip.Operate;
using Xmip.Surface;

namespace Xmip.Gui.Components;

// The AuditTable component's code; the component itself is AuditTable.razor.
public sealed partial class AuditTable
{
    /// <summary>The page of records.</summary>
    [Parameter, EditorRequired]
    public IReadOnlyList<AuditEntry> Records { get; set; } = [];

    /// <summary>What the view asked for them.</summary>
    [Parameter, EditorRequired]
    public AuditQuery Query { get; set; } = new();

    /// <summary>How many matched, of which this is a page.</summary>
    [Parameter]
    public int Matched { get; set; }

    /// <summary>The cluster a link carries, as every view's links do.</summary>
    [Parameter]
    public Carry? Carried { get; set; }

    // The columns shown, by the capability's words: which of them a page
    // shows is the page's to choose, what each sorts by is the capability's.
    private static readonly (string Column, string Heading)[] s_columns =
    [
        ("at", "time (UTC)"), ("node", "node"), ("program", "program"), ("action", "action"),
        ("phase", "phase"), ("severity", "severity"), ("summary", "summary"),
    ];

    private int Size => Query.Limit > 0 ? Query.Limit : Audit.Shown;

    private bool Sorted(string column) =>
        string.Equals(Query.Sort ?? "at", column, StringComparison.Ordinal);

    private string Arrow(string column) =>
        Sorted(column) ? Query.Descending ? " ▾" : " ▴" : string.Empty;

    private string? AriaSort(string column) =>
        Sorted(column) ? Query.Descending ? "descending" : "ascending" : null;

    // The column sorted already turns the other way; another starts newest,
    // or greatest, first for a time and a severity, and from the start of the
    // alphabet for words.
    private string Sort(string column)
    {
        string order = Sorted(column)
            ? Query.Descending ? "ascending" : "descending"
            : column is "at" or "severity" ? "descending" : "ascending";

        return ScopeLink.Audit(
            Query with { Sort = column, Order = order, Offset = 0 }, Carried);
    }

    private static string Summary(AuditEntry entry) =>
        entry.Summary.Length == 0 ? "—" : entry.Summary;

    private string Page(int offset) =>
        ScopeLink.Audit(Query with { Offset = offset }, Carried);
}
