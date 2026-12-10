using System.Globalization;
using Microsoft.AspNetCore.Components;
using Xmip.Gui.Surface;
using Xmip.Operate;
using Xmip.Surface;

namespace Xmip.Gui.Pages;

// The EventSubscriptions page's code; the page itself is EventSubscriptions.razor.
public sealed partial class EventSubscriptions
{
    [SupplyParameterFromQuery(Name = "location")] public string? AskedLocation { get; set; }
    [SupplyParameterFromQuery(Name = "id")] public string? AskedId { get; set; }
    [SupplyParameterFromQuery(Name = "pattern")] public string? AskedPattern { get; set; }
    [SupplyParameterFromQuery(Name = "sort")] public string? AskedSort { get; set; }
    [SupplyParameterFromQuery(Name = "order")] public string? AskedOrder { get; set; }

    private EventSubscriptionQuery Asking { get; set; } = new();

    private EventSubscriptionList Listed { get; set; } = EventSubscriptionList.Empty;

    private IReadOnlyList<EventSubscriptionRecord> Shown { get; set; } = [];

    private IReadOnlyList<UnheardRecord> Unheard { get; set; } = [];

    // The Event subscriptions selected for the action bar, held across the
    // view reading again.
    private Selection Picked { get; } = new();

    // What the query was refused, read again with the view.
    private string Refusal { get; set; } = string.Empty;

    private EventSubscriptionRecord? Detail =>
        Asking.Id is not null && Shown is [var one] ? one : null;

    private string Counted =>
        $"{English.Figure((ulong)Shown.Count)} of "
        + $"{English.Figure((ulong)Listed.EventSubscriptions.Count)} Event subscription(s) · "
        + $"{English.Figure((ulong)Shown.Count(s => s.Paused))} paused";

    private string PatternSaid =>
        !string.IsNullOrEmpty(Asking.Pattern)
            ? $"{English.Figure((ulong)Shown.Count)} Event subscription(s) match {Asking.Pattern}"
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

        Asking = new EventSubscriptionQuery
        {
            Location = location,
            Id = ulong.TryParse(AskedId, CultureInfo.InvariantCulture, out ulong id) ? id : null,
            Pattern = AskedPattern,
            Sort = AskedSort,
            Order = AskedOrder,
        };

        Listed = Surface.EventSubscriptions();
        Unheard = Asking.Unheard(Listed.Unheard);

        // Applied, chosen holds what is shown; refused, the refusal is said.
        _ = Asking.TryApply(
            Listed.EventSubscriptions,
            out IReadOnlyList<EventSubscriptionRecord>? chosen,
            out string? refused);
        Shown = chosen ?? [];
        Refusal = refused ?? string.Empty;
    }

    private string Link(EventSubscriptionQuery query) =>
        ScopeLink.EventSubscriptions(query, Carried);

    private void Patterned(string pattern) =>
        Nav.NavigateTo(Link(Asking with { Pattern = pattern.Length == 0 ? null : pattern }));

    // The node's figures, both summed in one pass over its records.
    private static string Figures(IEnumerable<EventSubscriptionRecord> node)
    {
        ulong queued = 0;
        ulong missed = 0;

        foreach (EventSubscriptionRecord one in node)
        {
            queued += one.Queued;
            missed += one.Missed;
        }

        return $"{English.Figure(queued)} queued · {English.Figure(missed)} missed";
    }
}
