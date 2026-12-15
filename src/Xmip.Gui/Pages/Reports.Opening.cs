using Xmip.Operate;
using Xmip.Surface;

namespace Xmip.Gui.Pages;

// Single-report openings have the same native boundary as regulation batches.
// Navigation cancels queued work; an active native call finishes before the
// next begins, and its result is discarded when its address has been left.
public sealed partial class Reports : IAsyncDisposable
{
    private Task _opening = Task.CompletedTask;
#pragma warning disable CA2213 // OpenAsync disposes its source after the native call drains.
    private CancellationTokenSource? _openingStop;
#pragma warning restore CA2213
    private bool _disposed;

    private bool Opening => _openingStop is not null;

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _disposed = true;
            _openingStop?.Cancel();
        }

        base.Dispose(disposing);
    }

    /// <summary>End the publication watch and drain any native opening before
    /// the host disposes its Report services.</summary>
    public async ValueTask DisposeAsync()
    {
        Dispose();
        await _opening.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
    }

    private async Task OpenAsync(
        Task previous, RuntimeReports reports, ReportProbe probe, ProgramAudit audit,
        CancellationTokenSource stop)
    {
        try
        {
            await previous.ConfigureAwait(
                ConfigureAwaitOptions.SuppressThrowing
                | ConfigureAwaitOptions.ContinueOnCapturedContext);
            if (_disposed || stop.IsCancellationRequested)
            {
                return;
            }

            Task<(ReportProbed? Report, string? Refusal)> opening =
                ProbeAsync(reports, probe, audit, stop.Token);
            await ((Task)opening).ConfigureAwait(
                ConfigureAwaitOptions.SuppressThrowing
                | ConfigureAwaitOptions.ContinueOnCapturedContext);

            if (!opening.IsCompletedSuccessfully)
            {
                await DispatchExceptionAsync(
                    opening.Exception?.InnerException ?? new TaskCanceledException(opening));
                return;
            }

            (ReportProbed? report, string? refusal) = await opening;

            if (_disposed || stop.IsCancellationRequested)
            {
                return;
            }

            Probed = report;
            Said = refusal ?? string.Empty;
        }
        finally
        {
            if (ReferenceEquals(_openingStop, stop))
            {
                _openingStop = null;
            }

            stop.Dispose();
            if (!_disposed)
            {
                StateHasChanged();
            }
        }
    }
}
