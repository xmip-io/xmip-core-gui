using Microsoft.AspNetCore.Components.Routing;
using Xmip.Abi.Operate;

namespace Xmip.Operations.Components.Pages;

// The Configure page's code; the page itself is Configure.razor.
#pragma warning disable CA1515 // Razor declares the component public; this part follows it.
public sealed partial class Configure
#pragma warning restore CA1515
{
    private const string Overview = "overview";
    private const string NodePrefix = "node:";
    private const string KindPrefix = "kind:";
    private const string Shared = "Shared by the cluster";
    private const string NodeTitle = "The node's own";

    // What "configured here" beside a node says it means.
    private const string ConfiguredHere =
        "the Node gui.toml names: its slice is shipped and planned here; nothing runs it here";

    private ClusterConfiguration? _cluster;
    private string _selection = Overview;
    private IReadOnlyList<string>? _entry;
    private IReadOnlyList<NodeDelivery> _deliveries = [];
    private string _newNode = "";
    private string _status = "";
    private bool _ok = true;

    // Where the operator was going when the page held them back for edits
    // not saved; null while nothing waits.
    private string? _leaving;

    // The last save found the file changed on disk by another editor.
    private bool _stale;

    protected override void OnInitialized()
    {
        // Configuration is the Operator's, not the Observer's (ADR-0009). An
        // Observer who reaches this URL directly is sent back to Monitor — the
        // role is assigned, so this is a guard, not a choice to reconsider.
        if (!Role.MayConfigure())
        {
            Nav.NavigateTo("/");
            return;
        }

        Load();
    }

    // The cluster's file as it is on disk now, whatever was edited here.
    private void Load()
    {
        _stale = false;

        try
        {
            _cluster = ClusterConfiguration.Open(Runtime.Delivery.ClusterPath);
            _status = _cluster.Exists
                ? $"editing {Path.GetFileName(_cluster.Path)}"
                : $"no file at {_cluster.Path} yet: add a node, then save";
            _ok = true;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            _cluster = null;
            _status = exception.Message;
            _ok = false;
        }
    }

    // Leaving with edits not saved is held, and the page asks what to do.
    private void Leaving(LocationChangingContext context)
    {
        if (_cluster is { Changed: true })
        {
            _leaving = context.TargetLocation;
            context.PreventNavigation();
        }
    }

    private void Stay()
    {
        _leaving = null;
    }

    // Saved, the way out is taken; a save that wrote nothing keeps the
    // operator here with the edits and the sentence that says why.
    private void SaveAndLeave()
    {
        string? target = _leaving;
        _leaving = null;
        Save();

        if (target is not null && _cluster is { Changed: false })
        {
            Nav.NavigateTo(target);
        }
    }

    private void DiscardAndLeave()
    {
        string? target = _leaving;
        _leaving = null;
        Discard();

        if (target is not null)
        {
            Nav.NavigateTo(target);
        }
    }

    // The edits not saved are dropped, and the file read again as it is.
    private void Discard()
    {
        Load();
        _deliveries = [];
        _entry = null;
    }

    private void Reload()
    {
        Discard();
        _status = $"reloaded {Path.GetFileName(_cluster?.Path)} from disk; edit again, then save";
    }

    // The kinds below the cluster and its nodes, as the runtime lists them.
    private IEnumerable<ArtifactView> Artifacts()
    {
        return _cluster?.Views.Views.Where(view => view.Kind is not ("cluster" or "node")) ?? [];
    }

    private IReadOnlyList<ArtifactEntry> NodeEntries()
    {
        return _cluster?.Views.Of("node")?.Entries ?? [];
    }

    // A node's own entries of a kind: those whose table is beneath the node's.
    private static IReadOnlyList<ArtifactEntry> Within(ArtifactView view, string node)
    {
        return (ArtifactEntry[])[.. view.Entries.Where(entry => Beneath(entry.Section, node))];
    }

    private static IReadOnlyList<ArtifactPlace> Places(ArtifactView view, string node)
    {
        return (ArtifactPlace[])[.. view.Places.Where(place => Beneath(place.Section, node))];
    }

    private static bool Beneath(IReadOnlyList<string> section, string node)
    {
        return section.Count > 2 && section[0] == "nodes" && section[1] == node;
    }

    private static string NodeKey(string node) => NodePrefix + node;

    // The row's class, which xmip.css colors it by.
    private static string Row(SliceStanding outcome) => outcome switch
    {
        SliceShipped => "shipped",
        SliceNotShipped => "notshipped",
        SliceRefused => "refused",
        null => throw UnionDefault.Of<SliceStanding>(),
    };

    private static string KindKey(string kind) => KindPrefix + kind;

    private string Sel(string key) => _entry is null && _selection == key ? "selected" : "";

    private static string Say(string? text, string unset) =>
        string.IsNullOrEmpty(text) ? unset : text;

    private void Show(string selection)
    {
        _selection = selection;
        _entry = null;
    }

    private void Open(ArtifactEntry entry)
    {
        _entry = entry.Section;
    }

    // The entry open now, found again by its section after every edit; one
    // that is gone — renamed or removed — returns the page to its list.
    private ArtifactEntry? CurrentEntry()
    {
        return _entry is null
            ? null
            : _cluster?.Views.Views
                .SelectMany(view => view.Entries)
                .FirstOrDefault(entry => entry.Section.SequenceEqual(_entry));
    }

    private string EntryKind(ArtifactEntry entry)
    {
        ArtifactView? view =
            _cluster?.Views.Views.FirstOrDefault(view => view.Entries.Contains(entry));
        return $"{view?.Title} {entry.Name}, {entry.Scope}";
    }

    // Every edit through the runtime: made, or refused in its words and
    // audited (ADR-0062). An edit is sent from a component below, whose own
    // event re-renders only itself, so the page re-renders too: the views,
    // the status and "changed, not saved" follow every edit.
    private bool Edit(ClusterEdit edit)
    {
        if (_cluster is null)
        {
            return false;
        }

        bool made = _cluster.TryEdit(edit, out string refusal);

        if (made)
        {
            _status = "edited; not saved";
            _ok = true;
        }
        else
        {
            Runtime.Refused(edit, _cluster.Path, refusal);
            _status = refusal;
            _ok = false;
        }

        StateHasChanged();
        return made;
    }

    private void AddNode()
    {
        if (Edit(new NodeAddition(_newNode.Trim())))
        {
            _newNode = "";
        }
    }

    // Saved as it stands, then judged by the runtime, then sliced for each
    // node and each slice shipped where it can go (ADR-0031, amendment
    // 2026-10-05): what the operator reads is the runtime's verdict on what
    // is on disk and every node's outcome.
    private void Save()
    {
        if (_cluster is null)
        {
            return;
        }

        ClusterSave saved = Runtime.Save(_cluster);
        _deliveries = saved.Nodes;
        _status = saved.Said;
        _stale = saved.Stale;
        _ok = saved.Valid
            && saved.Nodes.All(node => node.Outcome is not SliceRefused);
    }

    // The verdict is decided from the record and the sentence is shown
    // (ADR-0052 clause 4). What is validated is the text the editor holds,
    // saved or not (ADR-0027, amendment 2026-09-05).
    private void Validate()
    {
        if (_cluster is not null)
        {
            Show(Runtime.Validate(_cluster.Path, _cluster.Text));
        }
    }

    private void PlanNode()
    {
        Show(Runtime.PlanNode());
    }

    // What Plan says it does for the node configured here.
    private static string PlanTitle(string node) =>
        $"Slice the saved file for {node}, then validate it and publish its plan; "
        + "the node does not run here";

    private void Show(ConfigurationVerdict verdict)
    {
        _status = verdict.Said;
        _ok = verdict.Ok;
    }
}
