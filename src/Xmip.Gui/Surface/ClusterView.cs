using Microsoft.AspNetCore.Components;
using Xmip.Surface;

namespace Xmip.Gui.Surface;

/// <summary>
/// What each of the three views is: a face over one cluster of the set the
/// host holds (ADR-0052, amendment 2026-09-20). Which cluster is in the
/// address — <c>?cluster=&lt;name&gt;</c>, whatever the cluster was named — so
/// a link carries it, a reload keeps it and two browser tabs can watch two
/// clusters at once. A view told nothing, or
/// told a cluster this host does not hold, is on the first: a roll that ended
/// leaves a link behind, and the answer to that is the other cluster, never an
/// error page.
/// </summary>
/// <remarks>
/// The base exists so the pages stay what ADR-0052 clause 1 says they are —
/// thin faces. Choosing from the set, naming what was chosen and following
/// that cluster's change feed are one thing, written once; a page says how to
/// read a publication and nothing else. The watch moves with the address: a
/// view that kept watching the cluster it left would redraw on the wrong
/// publisher's tick, which is the silent kind of wrong this record exists to
/// stop.
/// </remarks>
public abstract class ClusterView : ComponentBase, IDisposable
{
    /// <inheritdoc />
    protected override void OnInitialized() => Surfaces.Changed += SelectionChanged;

    private void SelectionChanged(object? sender, EventArgs change) => _ = InvokeAsync(() =>
    {
        OnParametersSet();
        StateHasChanged();
    });

    /// <summary>The name the address gives the cluster in view.</summary>
    public const string Query = "cluster";

    // How the view awaits a watch: an end by cancellation does not throw, and
    // what follows runs on the renderer's context, as any lifecycle code.
    private const ConfigureAwaitOptions OnTheView =
        ConfigureAwaitOptions.SuppressThrowing | ConfigureAwaitOptions.ContinueOnCapturedContext;

#pragma warning disable CA2213 // End disposes it, once the watch it stops has drained.
    private CancellationTokenSource? _stop;
#pragma warning restore CA2213

    private string? _watched;

    // The watch running for the cluster in view; one that ended on its own —
    // a surface that gave up, or a feed that closed — is begun again on the
    // next parameter change rather than left silent. One that was ended is
    // kept until it has drained: the next watch awaits it, so two never draw
    // at once.
    private Task _watching = Task.CompletedTask;

    // The renderer sets an [Inject] property before any lifecycle method
    // runs, which the compiler cannot see; required cannot say it, because
    // a protected member may not be required on a public type.

    /// <summary>Every cluster this host holds.</summary>
    [Inject]
    protected ClusterSurfaces Surfaces { get; set; } = default!;

    /// <summary>The cluster the address asked for; null where it asked for
    /// none. <see cref="Cluster"/> is what came of it.</summary>
    [SupplyParameterFromQuery(Name = Query)]
    public string? Asked { get; set; }

    /// <summary>The publication this view reads: the asked cluster's, or the
    /// first where the host does not hold it.</summary>
    protected IOperatorSurface Surface => Surfaces.For(Asked);

    /// <summary>The cluster this view is on, as the chooser marks it.</summary>
    protected string Cluster => Surfaces.Showing(Asked);

    /// <summary>The cluster this view is on as every surface shows it: its
    /// short name, with the tooltip carrying the rest (ADR-0028, amendment
    /// 2026-11-28).</summary>
    protected ClusterNamed ShownCluster => ClusterNamed.Of(Cluster, Surface);

    /// <summary>What a link out of this view carries: the cluster where the
    /// host lists more than one. A host with one cluster writes the addresses
    /// it always wrote.</summary>
    protected Carry Carried => new(Surfaces.Several ? Cluster : null);

    /// <summary>What the view's filter box says: a pattern over the scopes,
    /// empty for none.</summary>
    protected string Pattern { get; private set; } = string.Empty;

    /// <summary>The filter over the publication last read. It narrows what is
    /// shown, never what the cluster is: a banner or a tile says the whole
    /// cluster whatever is typed, so no pattern can make a troubled estate
    /// look fine (ADR-0052, amendment 2026-09-19).</summary>
    protected ScopeFilter Filter { get; private set; } = ScopeFilter.None;

    /// <summary>The filter box changed: read again under the new
    /// pattern.</summary>
    protected void Filtered(string pattern)
    {
        Pattern = pattern;
        Read();
    }

    /// <summary>Set <see cref="Filter"/> over a publication just read; each
    /// view calls it from <see cref="Read"/> with its index.</summary>
    protected void Refilter(ScopeIndex index)
    {
        Filter = ScopeFilter.Over(index, Pattern);
    }

    /// <summary>Read the publication into whatever this view renders. Called
    /// on every parameter change and on every notice from the cluster in
    /// view; a view reads its index once here and answers from it.</summary>
    protected abstract void Read();

    /// <inheritdoc />
    public void Dispose()
    {
        Dispose(disposing: true);
        GC.SuppressFinalize(this);
    }

    /// <summary>Ends the watch, which drains after the view is gone; a view
    /// that holds more of its own ends it here too.</summary>
    protected virtual void Dispose(bool disposing)
    {
        if (disposing)
        {
            Surfaces.Changed -= SelectionChanged;
            _watching = End();
        }
    }

    /// <inheritdoc />
    protected override void OnParametersSet()
    {
        Read();

        if (_stop is not null
            && !_watching.IsCompleted
            && string.Equals(_watched, Cluster, StringComparison.Ordinal))
        {
            return;
        }

        _watched = Cluster;
        Task left = End();
        _stop = new CancellationTokenSource();
        _watching = ObserveAsync(Surface, left, _stop.Token);
    }

    // The watch's task is kept, not awaited, so a failure in it would be lost
    // and the view would freeze; it is handed to the renderer instead, which
    // reports it as it reports a failure in a lifecycle method. Leaving the
    // page, or moving to another cluster, cancels the watch: its normal end,
    // awaited without a throw.
    private async Task ObserveAsync(
        IOperatorSurface surface, Task left, CancellationToken cancellationToken)
    {
        await left.ConfigureAwait(OnTheView);

        Task followed = FollowAsync(surface, cancellationToken);

        await followed.ConfigureAwait(OnTheView);

        if (followed.IsCompletedSuccessfully
            || (followed.IsCanceled && cancellationToken.IsCancellationRequested))
        {
            return;
        }

        await DispatchExceptionAsync(
            followed.Exception?.InnerException ?? new TaskCanceledException(followed));
    }

    // Each notice from the cluster in view reads the publication again and
    // draws it.
    private async Task FollowAsync(IOperatorSurface surface, CancellationToken cancellationToken)
    {
        await foreach (SurfaceChange _ in surface.WatchReadingsAsync(cancellationToken))
        {
            await InvokeAsync(() =>
            {
                Read();
                StateHasChanged();
            });
        }
    }

    // The watch's token cancelled; what comes back is the watch drained and
    // its source disposed after it, so nothing reads a disposed token.
    private Task End()
    {
        if (_stop is not { } stop)
        {
            return _watching;
        }

        _stop = null;

        return DrainAsync(stop.CancelAsync(), _watching, stop);
    }

    private static async Task DrainAsync(
        Task cancelled, Task watching, CancellationTokenSource stop)
    {
        await cancelled.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        await watching.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        stop.Dispose();
    }
}
