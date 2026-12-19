using Microsoft.AspNetCore.Components;
using Xmip.Surface;

namespace Xmip.Gui.Components;

// The ScopeFilterBox component's code; the component itself is ScopeFilterBox.razor.
public sealed partial class ScopeFilterBox
{
    /// <summary>The pattern as the operator last left it.</summary>
    [Parameter]
    public string Pattern { get; set; } = string.Empty;

    /// <summary>Raised with what the operator typed, the empty string
    /// included — that is how a filter is taken off again.</summary>
    [Parameter]
    public EventCallback<string> PatternChanged { get; set; }

    /// <summary>What the view says about the filter: the count, or the
    /// refusal (<see cref="ScopeFilter.Said"/>).</summary>
    [Parameter]
    public string Said { get; set; } = string.Empty;

    /// <summary>Which view this box belongs to, so two of them on one page
    /// could never share an identifier.</summary>
    [Parameter]
    public string Id { get; set; } = "scope-filter";

    /// <summary>View controls that belong beside the filter, such as zoom and Fit.</summary>
    [Parameter]
    public RenderFragment? ChildContent { get; set; }

    private bool Refused =>
        Said.StartsWith("REFUSED", StringComparison.Ordinal);

    private Task Typed(ChangeEventArgs typed)
    {
        return PatternChanged.InvokeAsync(typed.Value?.ToString() ?? string.Empty);
    }
}
