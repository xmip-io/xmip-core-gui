using Microsoft.AspNetCore.Components;
using Xmip.Gui.Surface;
using Xmip.Surface;

namespace Xmip.Gui.Components;

// The AuditFilters component's code; the component itself is AuditFilters.razor.
public sealed partial class AuditFilters
{
    /// <summary>What the view asks now.</summary>
    [Parameter, EditorRequired]
    public AuditQuery Query { get; set; } = new();

    /// <summary>The subjects supported by this Audit reader.</summary>
    [Parameter]
    public IReadOnlyList<string> Categories { get; set; } = [];

    /// <summary>The severities the capability names, least first.</summary>
    [Parameter]
    public IReadOnlyList<string> Severities { get; set; } = [];

    /// <summary>The actions there are where the view stands.</summary>
    [Parameter]
    public IReadOnlyList<string> Actions { get; set; } = [];

    /// <summary>The address of the view with every filter taken off.</summary>
    [Parameter]
    public string Cleared { get; set; } = ScopeLink.AuditPath;

    /// <summary>Raised with the query a change asks for, from its first
    /// page.</summary>
    [Parameter]
    public EventCallback<AuditQuery> Changed { get; set; }

    // The action asked for stays offered when nothing else carries it, so the
    // box never shows a choice it does not hold.
    private IEnumerable<string> Offered =>
        Query.Action is { Length: > 0 } asked && !Actions.Contains(asked)
            ? [asked, .. Actions]
            : Actions;

    private bool Filtering =>
        !string.IsNullOrEmpty(Query.Category)
        || !string.IsNullOrEmpty(Query.Severity) || !string.IsNullOrEmpty(Query.Action)
        || !string.IsNullOrEmpty(Query.From) || !string.IsNullOrEmpty(Query.To)
        || !string.IsNullOrEmpty(Query.Pattern);

    private Task Category(ChangeEventArgs changed) =>
        Changed.InvokeAsync(Query with { Category = Text(changed), Action = null, Offset = 0 });

    private Task Severity(ChangeEventArgs changed) =>
        Changed.InvokeAsync(Query with { Severity = Text(changed), Offset = 0 });

    private Task Action(ChangeEventArgs changed) =>
        Changed.InvokeAsync(Query with { Action = Text(changed), Offset = 0 });

    private Task From(ChangeEventArgs changed) =>
        Changed.InvokeAsync(Query with { From = Text(changed), Offset = 0 });

    private Task To(ChangeEventArgs changed) =>
        Changed.InvokeAsync(Query with { To = Text(changed), Offset = 0 });

    private static string? Text(ChangeEventArgs changed) =>
        changed.Value?.ToString() is { Length: > 0 } text ? text : null;
}
