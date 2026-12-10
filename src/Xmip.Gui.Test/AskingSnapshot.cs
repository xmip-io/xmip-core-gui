using Xmip.Abi.Operate;
using Xmip.Operate;
using Xmip.Surface;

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
    private readonly SnapshotOperator read = new(path);

    /// <inheritdoc />
    public string Source => read.Source;

    /// <inheritdoc />
    /// <remarks>Empty: every act is asked, as at a node's door.</remarks>
    public string Declines => string.Empty;

    /// <inheritdoc />
    /// <remarks>As a test says it: empty, this machine, unless a test reads
    /// the snapshot as a cluster on another machine.</remarks>
    public string Elsewhere { get; init; } = string.Empty;

    /// <inheritdoc />
    public ScopeIndex Index()
    {
        return read.Index();
    }

    /// <inheritdoc />
    public IReadOnlyList<HealthRecord> Health(string scope)
    {
        return read.Health(scope);
    }

    /// <inheritdoc />
    public Figures Figures(string scope)
    {
        return read.Figures(scope);
    }

    /// <inheritdoc />
    public MeasurementRecord? Measure(string scope, Counted counted)
    {
        return read.Measure(scope, counted);
    }

    /// <inheritdoc />
    public TopologySnapshot Topology()
    {
        return read.Topology();
    }

    /// <inheritdoc />
    public RunHeader Run()
    {
        return read.Run();
    }

    /// <inheritdoc />
    public PublishedNaming Naming()
    {
        return read.Naming();
    }

    /// <inheritdoc />
    public string Root()
    {
        return read.Root();
    }

    /// <inheritdoc />
    public IAsyncEnumerable<SurfaceChange> WatchAsync(CancellationToken stop = default)
    {
        return read.WatchAsync(stop);
    }

    /// <inheritdoc />
    public EventSubscriptionList EventSubscriptions()
    {
        return read.EventSubscriptions();
    }

    /// <inheritdoc />
    public SubscriptionList Subscriptions()
    {
        return read.Subscriptions();
    }

    /// <inheritdoc />
    public DeadMessageList DeadMessages()
    {
        return read.DeadMessages();
    }

    /// <inheritdoc />
    public WorkProcessInstanceList WorkProcessInstances()
    {
        return read.WorkProcessInstances();
    }

    /// <inheritdoc />
    public FailedMessageList FailedMessages(string scope, ulong from = 0, uint most = 0)
    {
        return read.FailedMessages(scope, from, most);
    }

    /// <inheritdoc />
    public IReadOnlyList<ObjectActed> Act(
        uint action, IReadOnlyList<IActionable> objects, string who, HeldCaller? caller)
    {
        return read.Act(action, objects, who, caller);
    }

    /// <inheritdoc />
    public string PauseScope(string scope, string who, HeldCaller? caller)
    {
        return read.PauseScope(scope, who, caller);
    }

    /// <inheritdoc />
    public string ResumeScope(string scope, HeldCaller? caller)
    {
        return read.ResumeScope(scope, caller);
    }

    /// <inheritdoc />
    public ScopeOperation Control(string scope, ScopeAction action, string who, HeldCaller? caller)
    {
        return read.Control(scope, action, who, caller);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        read.Dispose();
    }
}
