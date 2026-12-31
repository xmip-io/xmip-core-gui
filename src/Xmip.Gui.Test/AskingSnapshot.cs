using Xmip.Abi.Operate;
using Xmip.Operate;
using Xmip.Surface;
using System.Diagnostics.CodeAnalysis;

namespace Xmip.Gui.Test;

/// <summary>
/// A published snapshot asked as a node's door is asked: every read is the
/// snapshot's and every act is asked of it, which declines each in its own
/// words (<see cref="SnapshotOperator.NotActed"/>), but this surface says it
/// declines none, as a node's listener says — so a view's action bar offers
/// its acts, and a test sees what the view handed the bar, through the one
/// gate and into the host's audit. Over the snapshot itself the bar offers
/// none (ADR-0052, amendment 2026-12-09).
/// </summary>
internal sealed class AskingSnapshot(string path) : IOperatorSurface, IDisposable
{
    private readonly SnapshotOperator _read = new(path);

    /// <inheritdoc />
    public string Source => _read.Source;

    /// <inheritdoc />
    /// <remarks>Empty: every act is asked, as at a node's door.</remarks>
    public string Declines => string.Empty;

    /// <inheritdoc />
    /// <remarks>As a test says it: empty, this machine, unless a test reads
    /// the snapshot as a cluster on another machine.</remarks>
    public string Elsewhere { get; init; } = string.Empty;

    /// <summary>The test's real audit fixture, read through the native query.</summary>
    public ProgramAudit? AuditSource { get; init; }

    /// <summary>A controlled in-flight read for navigation tests.</summary>
    public Action<AuditQuery>? BeforeAudit { get; init; }

    /// <inheritdoc />
    public bool TryAudit(
        AuditQuery query, HeldCaller? caller,
        [NotNullWhen(true)] out AuditRead? read,
        [NotNullWhen(false)] out string? refusal)
    {
        if (AuditSource is { } source)
        {
            BeforeAudit?.Invoke(query);
            return source.TryRead(query, out read, out refusal);
        }
        read = null;
        refusal = "No audit connection for this test source.";
        return false;
    }

    /// <inheritdoc />
    public ScopeIndex Index()
    {
        return _read.Index();
    }

    /// <inheritdoc />
    public IReadOnlyList<HealthRecord> Health(string scope)
    {
        return _read.Health(scope);
    }

    /// <inheritdoc />
    public Figures Figures(string scope)
    {
        return _read.Figures(scope);
    }

    /// <inheritdoc />
    public MeasurementRecord? Measure(string scope, Counted counted)
    {
        return _read.Measure(scope, counted);
    }

    /// <inheritdoc />
    public TopologySnapshot Topology()
    {
        return _read.Topology();
    }

    /// <inheritdoc />
    public RunHeader Run()
    {
        return _read.Run();
    }

    /// <inheritdoc />
    public PublishedNaming Naming()
    {
        return _read.Naming();
    }

    /// <inheritdoc />
    public string Root()
    {
        return _read.Root();
    }

    /// <inheritdoc />
    public IAsyncEnumerable<SurfaceChange> WatchAsync(CancellationToken stop = default)
    {
        return _read.WatchAsync(stop);
    }

    /// <inheritdoc />
    public EventSubscriptionList EventSubscriptions()
    {
        return _read.EventSubscriptions();
    }

    /// <inheritdoc />
    public SubscriptionList Subscriptions()
    {
        return _read.Subscriptions();
    }

    /// <inheritdoc />
    public XmipDeadMessageList DeadMessages()
    {
        return _read.DeadMessages();
    }

    /// <inheritdoc />
    public WorkProcessInstanceList WorkProcessInstances()
    {
        return _read.WorkProcessInstances();
    }

    /// <inheritdoc />
    public XmipFailedMessageList FailedMessages(string scope, ulong from = 0, uint most = 0)
    {
        return _read.FailedMessages(scope, from, most);
    }

    /// <inheritdoc />
    public IReadOnlyList<ObjectActed> Act(
        uint action, IReadOnlyList<IActionable> objects, string who, HeldCaller? caller)
    {
        return _read.Act(action, objects, who, caller);
    }

    /// <inheritdoc />
    public string PauseScope(string scope, string who, HeldCaller? caller)
    {
        return _read.PauseScope(scope, who, caller);
    }

    /// <inheritdoc />
    public string ResumeScope(string scope, HeldCaller? caller)
    {
        return _read.ResumeScope(scope, caller);
    }

    /// <inheritdoc />
    public ScopeOperation Control(string scope, ScopeAction action, string who, HeldCaller? caller)
    {
        return _read.Control(scope, action, who, caller);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _read.Dispose();
    }
}
