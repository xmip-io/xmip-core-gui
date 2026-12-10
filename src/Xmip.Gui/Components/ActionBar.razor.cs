using Microsoft.AspNetCore.Components;
using Xmip.Abi.Operate;
using Xmip.Gui.Surface;
using Xmip.Operate;
using Xmip.Surface;

namespace Xmip.Gui.Components;

// The ActionBar component's code; the component itself is ActionBar.razor.
public sealed partial class ActionBar
{
    /// <summary>The surface the view reads and acts through.</summary>
    [Parameter, EditorRequired]
    public required IOperatorSurface Surface { get; set; }

    /// <summary>The objects selected, as the view lists them now: each in
    /// the state it is found in, which an act carries as expected.</summary>
    [Parameter, EditorRequired]
    public IReadOnlyList<IActionable> Objects { get; set; } = [];

    /// <summary>Raised once an action was taken, for the view to read
    /// again.</summary>
    [Parameter]
    public EventCallback Acted { get; set; }

    // The selected, by type, each with every action it declares and whether
    // it applies, read once per change of what is selected.
    private IReadOnlyList<Group> Groups { get; set; } = [];

    // The action chosen and its preview, waiting for a confirmation; null
    // where none waits.
    private Asked? Asking { get; set; }

    // What came of the last action, one per object, until the next.
    private IReadOnlyList<ObjectActed> Results { get; set; } = [];

    /// <inheritdoc />
    protected override void OnParametersSet()
    {
        Groups = [.. Objects
            .GroupBy(one => one.TypeNumber)
            .Select(Grouped)
            .OfType<Group>()];

        // A preview stands for what was selected when it was asked, each
        // object in the state it was found in then — what the act carries as
        // expected, so the node refuses one that moved meanwhile. A view
        // reading again keeps it; once the selection changes it is asked
        // again, never confirmed over other objects.
        if (Asking is { } asked && !Groups.Any(group => group.Type.Number == asked.Type.Number
            && group.Objects.Select(Named).SequenceEqual(asked.Objects.Select(Named))))
        {
            Asking = null;
        }
    }

    // An object by its node and what it is called there.
    private static (string Node, string Target) Named(IActionable one) => (one.Node, one.Target);

    // One type's selected and its actions; null for a type the runtime does
    // not declare, which offers nothing.
    private Group? Grouped(IGrouping<ushort, IActionable> selected)
    {
        if (RuntimeLibrary.Rules.Actions.Of(selected.Key) is not { } type)
        {
            return null;
        }

        IReadOnlyList<IActionable> objects = [.. selected];
        string grayed = ActSaid.Grayed(Surface, Role);

        return new Group(
            type,
            objects,
            [.. type.Actions.Select(action => Offered(action, objects, grayed))]);
    }

    // Whether an action applies to any of the objects, and the tooltip that
    // says so: what it does, else why it is grayed — the runtime's preview
    // per object, an action that is no act in its own words, or, before any
    // object, the surface's words where it declines every act or the gate's
    // refusal for a role that may not act (ActSaid.Grayed).
    private Offer Offered(
        ActionDeclared action, IReadOnlyList<IActionable> objects, string grayed)
    {
        ActionPreview preview = Surface.Preview(action.Id, objects);
        string[] why =
        [
            .. preview.Objects.Where(one => !one.Applies).Select(one => one.Said)
                .Where(said => said.Length > 0).Distinct(StringComparer.Ordinal),
        ];

        if (action.Kind != ActionKind.Act)
        {
            return new Offer(action, preview, false, why.Length > 0 ? why[0] : action.Says);
        }

        if (grayed.Length > 0)
        {
            return new Offer(action, preview, false, grayed);
        }

        if (preview.Acts == 0)
        {
            return new Offer(action, preview, false, string.Join("; ", why));
        }

        string title = preview.Acts == objects.Count
            ? action.Says
            : $"{action.Says} Applies to {preview.Acts} of {objects.Count}: "
                + string.Join("; ", why);

        return new Offer(action, preview, true, title);
    }

    private static string Selected(Group group) =>
        $"{group.Objects.Count} {group.Type.Name}(s) selected: every action {group.Type.Called} "
        + "takes, those that do not apply grayed with why";

    // An action chosen: its preview shown, nothing asked of any node yet. A
    // grayed one asks nothing; its tooltip says why.
    private void Ask(Group group, Offer offer)
    {
        if (!offer.Applies)
        {
            return;
        }

        Asking = new Asked(group.Type, offer, group.Objects, offer.Preview);
        Results = [];
    }

    private void Keep()
    {
        Asking = null;
    }

    // Confirmed: taken through the one gate as the proven caller, once for
    // every object it applies to, each node asked once with all of its own;
    // an object it does not apply to is not asked, and said with why. One
    // result and one audit record per object.
    private async Task Confirm()
    {
        if (Asking is not { } asked)
        {
            return;
        }

        Asking = null;

        string who = Role.Who ?? string.Empty;
        IActionable[] applying =
        [
            .. asked.Objects.Where((_, at) => asked.Preview.Objects[at].Applies),
        ];
        IReadOnlyList<ObjectActed> taken = applying.Length == 0
            ? []
            : new GatedOperator(Surface, Role, Audited)
                .Act(asked.Offer.Action.Id, applying, who, Role.Caller);
        Queue<ObjectActed> answered = new(taken);
        List<ObjectActed> results = [];

        for (int at = 0; at < asked.Objects.Count; at++)
        {
            ObjectPreview seen = asked.Preview.Objects[at];
            ObjectActed done = seen.Applies && answered.Count > 0
                ? answered.Dequeue()
                : new ObjectActed(
                    seen.Node, seen.Target, asked.Type.Name, asked.Offer.Action.Name,
                    Xmip.Abi.Operate.Acted.Refused, $"not asked: {seen.Said}");

            if (seen.Applies)
            {
                ActSaid.Record(Audited, (asked.Type, asked.Offer.Action), done, who);
            }

            results.Add(done);
        }

        Results = results;
        await Acted.InvokeAsync();
    }

    // One type's selected objects and its actions as offered.
    private sealed record Group(
        ObjectType Type, IReadOnlyList<IActionable> Objects, IReadOnlyList<Offer> Offers);

    // An action as offered: whether it applies to any object, and its
    // tooltip.
    private sealed record Offer(
        ActionDeclared Action, ActionPreview Preview, bool Applies, string Title);

    // An action chosen and its preview, waiting for a confirmation.
    private sealed record Asked(
        ObjectType Type, Offer Offer, IReadOnlyList<IActionable> Objects, ActionPreview Preview);
}
