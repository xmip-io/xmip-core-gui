using Microsoft.AspNetCore.Components;
using Xmip.Abi.Operate;
using Xmip.Gui.Surface;
using Xmip.Surface;

namespace Xmip.Gui.Components;

public sealed partial class PartyAdministration
{
    [Inject] private IServiceProvider Services { get; set; } = null!;
    [Inject] private ClusterSurfaces Surfaces { get; set; } = null!;
    [Inject] private RoleContext Role { get; set; } = null!;
    [Inject] private ProgramAudit Audited { get; set; } = null!;

    /// <summary>The cluster selected, whose own file is read and changed:
    /// never another's.</summary>
    [Parameter, EditorRequired] public string Cluster { get; set; } = string.Empty;
    [Parameter] public IReadOnlyList<string> SecretNames { get; set; } = [];
    [Parameter] public EventCallback<IReadOnlyList<ArtifactEntry>> Changed { get; set; }

    private ClusterConfiguration? _cluster;
    private ClusterSource? _source;
    private string? _openedFor;
    private IReadOnlyList<NodeDelivery> _delivered = [];
    private string _status = string.Empty;
    private string _filter = string.Empty;
    private string _party = string.Empty;
    private string _mechanism = string.Empty;
    private string _value = string.Empty;
    private string _secret = string.Empty;
    private string _direction = IdentityDirection.Incoming;
    private int? _index;
    private bool NeedsReload { get; set; }

    private IReadOnlyList<ArtifactEntry> Parties => _cluster?.Views.Of("party")?.Entries ?? [];
    private bool Ready => !NeedsReload && _party.Trim().Length > 0 && _mechanism.Trim().Length > 0
        && _value.Trim().Length > 0
        && (_direction == IdentityDirection.Incoming || _secret.Trim().Length > 0);

    protected override async Task OnParametersSetAsync()
    {
        // A publication's tick sets the parameters too: only another cluster
        // is opened anew, so what a person typed stays.
        if (_openedFor == Cluster)
        {
            return;
        }

        _openedFor = Cluster;
        _delivered = [];
        NeedsReload = false;
        Clear();

        if (TryOpen())
        {
            await Changed.InvokeAsync(Parties);
        }
    }

    // The selected cluster's own file; false with why in the status where the
    // host names none for it, the role may not configure it or it does not
    // read.
    private bool TryOpen()
    {
        _cluster = null;
        _status = string.Empty;

        if (!Role.MayConfigure())
        {
            return false;
        }

        ReportHosting? hosting = Services.GetService(typeof(ReportHosting)) as ReportHosting;
        _source = ClusterSource.Selected(Surfaces, Cluster, hosting?.Probed);

        if (_source is null)
        {
            _status = $"REFUSED: this host names no configuration file for {Cluster}, "
                + "so its Parties are neither read nor changed here.";
            return false;
        }

        try
        {
            ClusterConfiguration opened = ClusterConfiguration.Open(_source.Path);

            if (!Role.At(opened.Views.Cluster).MayConfigure())
            {
                _status = "No configuration grant for this cluster.";
                return false;
            }

            if (!opened.Editable)
            {
                _status = opened.Refusal;
                return false;
            }

            _cluster = opened;
            return true;
        }
        catch (Exception unread) when (unread is IOException or UnauthorizedAccessException)
        {
            _status = unread.Message;
            return false;
        }
    }

    private bool Visible(ArtifactEntry party) =>
        IdentityDirection.Matches(_filter, IdentityDirection.Of(party.Identities));

    private void NewParty()
    {
        _index = null;
    }

    private void Edit(string party, PartyIdentityRecord identity, int index)
    {
        _party = party;
        _mechanism = identity.Mechanism;
        _direction = identity.Purpose;
        _value = identity.Value;
        _secret = identity.Secret ?? string.Empty;
        _index = index;
    }

    private void Clear()
    {
        _index = null;
        _party = _mechanism = _value = _secret = string.Empty;
        _direction = IdentityDirection.Incoming;
    }

    private async Task Reload()
    {
        if (!TryOpen())
        {
            return;
        }

        NeedsReload = false;
        Clear();
        _status = "Reloaded the cluster configuration; unsaved form values were discarded.";
        await Changed.InvokeAsync(Parties);
    }

    // A file that is not the one this host delivers is saved and sliced
    // nowhere, which is said.
    private string Saved(string party) => _source?.Delivery is null
        ? $"Saved the central identity for {party}. This host delivers no slices of {Cluster}."
        : $"Saved the central identity for {party}.";

    private async Task Save()
    {
        if (!Role.MayConfigure() || !Ready || _cluster is null
            || !Role.At(_cluster.Views.Cluster).MayConfigure())
        {
            return;
        }
        PartyIdentityAssignment edit = new(_party.Trim(), _mechanism.Trim(), _direction,
            _value.Trim(), _secret.Trim(), _index);
        bool saved = false;
        try
        {
            if (!_cluster.TryEdit(edit, out string refusal))
            {
                _status = refusal;
                return;
            }
            saved = _cluster.TryWrite(Role, out refusal, () =>
                _delivered = _source?.Delivery?.Deliver(_cluster, Role) ?? []);
            NeedsReload = !saved;
            _status = saved ? Saved(edit.Party) : refusal;
            if (saved)
            {
                Clear();
                await Changed.InvokeAsync(Parties);
            }
        }
        catch (Exception refused) when (refused is IOException or UnauthorizedAccessException)
        {
            NeedsReload = true;
            _status = refused.Message;
        }
        finally
        {
            Audited.Record("party.identity", saved ? AuditPhase.Execute : AuditPhase.Failure,
                saved ? AuditSeverity.Information : AuditSeverity.Warning, _status,
                new Dictionary<string, string>
                {
                    ["cluster"] = Cluster,
                    ["party"] = edit.Party,
                    ["purpose"] = edit.Purpose,
                    ["mechanism"] = edit.Mechanism,
                    ["who"] = Role.Who ?? string.Empty,
                });
        }
    }
}
