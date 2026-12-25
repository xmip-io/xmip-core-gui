using Microsoft.AspNetCore.Components;
using Xmip.Abi.Operate;
using Xmip.Gui.Surface;
using Xmip.Surface;

namespace Xmip.Gui.Components;

public sealed partial class PartyAdministration
{
    [Inject] private IServiceProvider Services { get; set; } = null!;
    [Inject] private RoleContext Role { get; set; } = null!;
    [Inject] private ProgramAudit Audited { get; set; } = null!;

    [Parameter] public IReadOnlyList<string> SecretNames { get; set; } = [];
    [Parameter] public EventCallback<IReadOnlyList<ArtifactEntry>> Changed { get; set; }

    private ClusterConfiguration? _cluster;
    private SliceDelivery? _delivery;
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

    protected override async Task OnInitializedAsync()
    {
        if (!Role.MayConfigure())
        {
            return;
        }
        _delivery = (Services.GetService(typeof(ReportHosting)) as ReportHosting)?.Probed;
        if (_delivery is null)
        {
            _status = "No cluster configuration is named by this host.";
            return;
        }
        try
        {
            _cluster = ClusterConfiguration.Open(_delivery.ClusterPath);
            if (!Role.At(_cluster.Views.Cluster).MayConfigure())
            {
                _cluster = null;
                _status = "No configuration grant for this cluster.";
                return;
            }
            if (!_cluster.Editable)
            {
                _status = _cluster.Refusal;
                _cluster = null;
                return;
            }
            await Changed.InvokeAsync(Parties);
        }
        catch (Exception unread) when (unread is IOException or UnauthorizedAccessException)
        {
            _status = unread.Message;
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
        if (_delivery is null)
        {
            return;
        }
        try
        {
            _cluster = ClusterConfiguration.Open(_delivery.ClusterPath);
            if (!Role.At(_cluster.Views.Cluster).MayConfigure())
            {
                _cluster = null;
                _status = "No configuration grant for this cluster.";
                return;
            }
            NeedsReload = false;
            Clear();
            _status = "Reloaded the cluster configuration; unsaved form values were discarded.";
            await Changed.InvokeAsync(Parties);
        }
        catch (Exception unread) when (unread is IOException or UnauthorizedAccessException)
        {
            _status = unread.Message;
        }
    }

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
                _delivered = _delivery?.Deliver(_cluster, Role) ?? []);
            NeedsReload = !saved;
            _status = saved ? $"Saved the central identity for {_party}." : refusal;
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
                    ["party"] = edit.Party,
                    ["purpose"] = edit.Purpose,
                    ["mechanism"] = edit.Mechanism,
                    ["who"] = Role.Who ?? string.Empty,
                });
        }
    }
}
