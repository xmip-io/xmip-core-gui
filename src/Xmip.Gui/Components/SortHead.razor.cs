using Microsoft.AspNetCore.Components;

namespace Xmip.Gui.Components;

// The SortHead component's code; the component itself is SortHead.razor.
public sealed partial class SortHead
{
    /// <summary>The columns shown, each by the query's word and its
    /// heading.</summary>
    [Parameter, EditorRequired]
    public IReadOnlyList<(string Column, string Heading)> Columns { get; set; } = [];

    /// <summary>The column the rows are ordered by now.</summary>
    [Parameter, EditorRequired]
    public string By { get; set; } = string.Empty;

    /// <summary>Whether that order is greatest first.</summary>
    [Parameter]
    public bool Descending { get; set; }

    /// <summary>The address ordering by a column, and descending or
    /// not.</summary>
    [Parameter, EditorRequired]
    public Func<string, string?, string> Link { get; set; } = (_, _) => string.Empty;

    /// <summary>Whether every row shown is selected.</summary>
    [Parameter]
    public bool AllPicked { get; set; }

    /// <summary>Raised with whether every row shown is to be selected; none
    /// where the rows beneath select nothing.</summary>
    [Parameter]
    public EventCallback<bool> PickAll { get; set; }

    private bool Sorted(string column) => string.Equals(By, column, StringComparison.Ordinal);

    private string Sort(string column) =>
        Link(column, Sorted(column) && !Descending ? "descending" : null);

    private string Arrow(string column) =>
        Sorted(column) ? (Descending ? " ↓" : " ↑") : string.Empty;

    private string AriaSort(string column) =>
        Sorted(column) ? (Descending ? "descending" : "ascending") : "none";
}
