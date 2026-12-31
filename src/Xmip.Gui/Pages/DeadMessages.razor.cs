using Microsoft.AspNetCore.Components;
using Xmip.Gui.Surface;
using Xmip.Operate;
using Xmip.Surface;

namespace Xmip.Gui.Pages;

// The DeadMessages page's code; the page itself is DeadMessages.razor.
public sealed partial class DeadMessages
{
    [SupplyParameterFromQuery(Name = "location")] public string? AskedLocation { get; set; }
    [SupplyParameterFromQuery(Name = "message")] public string? AskedMessage { get; set; }
    [SupplyParameterFromQuery(Name = "pattern")] public string? AskedPattern { get; set; }
    [SupplyParameterFromQuery(Name = "sort")] public string? AskedSort { get; set; }
    [SupplyParameterFromQuery(Name = "order")] public string? AskedOrder { get; set; }

    private XmipDeadMessageQuery Asking { get; set; } = new();

    private XmipDeadMessageList Listed { get; set; } = XmipDeadMessageList.Empty;

    private IReadOnlyList<XmipDeadMessageRecord> Shown { get; set; } = [];

    // The Messages selected for the action bar, held across the view reading
    // again.
    private Selection Picked { get; } = new();

    // What the query was refused, read again with the view.
    private string Refusal { get; set; } = string.Empty;

    private XmipDeadMessageRecord? Detail =>
        Asking.Message is not null && Shown is [var one] ? one : null;

    private string Counted =>
        $"{English.Figure((ulong)Shown.Count)} of "
        + $"{English.Figure((ulong)Listed.DeadMessages.Count)} Message(s) in the Dead Message "
        + "Queue · each node publishes its oldest hundred";

    private string PatternSaid =>
        !string.IsNullOrEmpty(Asking.Pattern)
            ? $"{English.Figure((ulong)Shown.Count)} Message(s) match {Asking.Pattern}"
            : string.Empty;

    protected override void Read()
    {
        // A view asked for a cluster and for no one in it stands at that
        // cluster: the scope its publisher publishes at, never a name.
        string? location = AskedLocation;
        if (location is null && Asked is not null)
        {
            location = Surface.Root();
        }

        Asking = new XmipDeadMessageQuery
        {
            Location = location,
            Message = string.IsNullOrEmpty(AskedMessage) ? null : AskedMessage,
            Pattern = AskedPattern,
            Sort = AskedSort,
            Order = AskedOrder,
        };

        Listed = Surface.DeadMessages();
        // Applied, chosen holds what is shown; refused, the refusal is said.
        _ = Asking.TryApply(
            Listed.DeadMessages,
            out IReadOnlyList<XmipDeadMessageRecord>? chosen,
            out string? refused);
        Shown = chosen ?? [];
        Refusal = refused ?? string.Empty;
    }

    private string Link(XmipDeadMessageQuery query) => ScopeLink.DeadMessages(query, Carried);

    private void Patterned(string pattern) =>
        Nav.NavigateTo(Link(Asking with { Pattern = pattern.Length == 0 ? null : pattern }));

    private static string Evidence(IEnumerable<XmipDeadMessageRecord> node) =>
        $"oldest {English.Age(node.Min(m => m.Received))}";

    private static string Figures(IEnumerable<XmipDeadMessageRecord> node) =>
        $"{English.Figure((ulong)node.Sum(m => m.Declines.Count))} decline(s)";
}
