using Microsoft.AspNetCore.Components;
using Xmip.Operate;

namespace Xmip.Gui.Components;

// The AuditDetail component's code; the component itself is AuditDetail.razor.
public sealed partial class AuditDetail
{
    /// <summary>The record.</summary>
    [Parameter, EditorRequired]
    public required AuditEntry Entry { get; set; }

    private IEnumerable<(string Name, string? Value)> Fields =>
    [
        ("at", Entry.At),
        ("program", Entry.Program),
        ("host", Entry.Host),
        ("process", Entry.Process),
        ("location", Entry.Location),
        ("cluster", Entry.Cluster),
        ("node", Entry.Node),
        ("category", string.Join(", ", Entry.Categories)),
        ("action", Entry.Action),
        ("phase", Entry.Phase),
        ("severity", Entry.Severity),
        ("audit id", Entry.AuditId),
    ];

    private static IEnumerable<KeyValuePair<string, string>> Ordered(
        IReadOnlyDictionary<string, string> said) =>
        said.OrderBy(pair => pair.Key, StringComparer.Ordinal);
}
