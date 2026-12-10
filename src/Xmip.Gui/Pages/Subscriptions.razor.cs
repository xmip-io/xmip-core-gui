using Microsoft.AspNetCore.Components;
using Xmip.Gui.Surface;
using Xmip.Operate;
using Xmip.Surface;

namespace Xmip.Gui.Pages;

// The Subscriptions page's code; the page itself is Subscriptions.razor.
public sealed partial class Subscriptions
{
    [SupplyParameterFromQuery(Name = "location")] public string? AskedLocation { get; set; }
    [SupplyParameterFromQuery(Name = "name")] public string? AskedName { get; set; }
    [SupplyParameterFromQuery(Name = "pattern")] public string? AskedPattern { get; set; }
    [SupplyParameterFromQuery(Name = "sort")] public string? AskedSort { get; set; }
    [SupplyParameterFromQuery(Name = "order")] public string? AskedOrder { get; set; }

    private SubscriptionQuery Asking { get; set; } = new();

    private SubscriptionList Listed { get; set; } = SubscriptionList.Empty;

    private IReadOnlyList<SubscriptionRecord> Shown { get; set; } = [];

    // The Subscriptions selected for the action bar, held across the view
    // reading again.
    private Selection Picked { get; } = new();

    // What the query was refused, read again with the view.
    private string Refusal { get; set; } = string.Empty;

    private SubscriptionRecord? Detail =>
        Asking.Name is not null && Shown is [var one] ? one : null;

    private string Counted =>
        $"{English.Figure((ulong)Shown.Count)} of "
        + $"{English.Figure((ulong)Listed.Subscriptions.Count)} Subscription(s) · "
        + $"{English.Figure((ulong)Shown.Count(s => s.Paused))} paused";

    private string PatternSaid =>
        !string.IsNullOrEmpty(Asking.Pattern)
            ? $"{English.Figure((ulong)Shown.Count)} Subscription(s) match {Asking.Pattern}"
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

        Asking = new SubscriptionQuery
        {
            Location = location,
            Name = string.IsNullOrEmpty(AskedName) ? null : AskedName,
            Pattern = AskedPattern,
            Sort = AskedSort,
            Order = AskedOrder,
        };

        Listed = Surface.Subscriptions();

        // Applied, chosen holds what is shown; refused, the refusal is said.
        _ = Asking.TryApply(
            Listed.Subscriptions,
            out IReadOnlyList<SubscriptionRecord>? chosen,
            out string? refused);
        Shown = chosen ?? [];
        Refusal = refused ?? string.Empty;
    }

    private string Link(SubscriptionQuery query) => ScopeLink.Subscriptions(query, Carried);

    private void Patterned(string pattern) =>
        Nav.NavigateTo(Link(Asking with { Pattern = pattern.Length == 0 ? null : pattern }));

    // The node's figures, both summed in one pass over its records.
    private static string Figures(IEnumerable<SubscriptionRecord> node)
    {
        ulong pickedUp = 0;
        ulong held = 0;

        foreach (SubscriptionRecord one in node)
        {
            pickedUp += one.PickedUp;
            held += one.Held;
        }

        return $"{English.Figure(pickedUp)} picked up · {English.Figure(held)} held";
    }
}
