using Xmip.Operate;
using Xmip.Surface;

namespace Xmip.Gui.Pages;

// One read at a time, away from the renderer. A cluster change discards the old
// answer before the current connection is asked; no local audit is substituted.
public sealed partial class Audit : IAsyncDisposable
{
    private Task _reading = Task.CompletedTask;
    private IOperatorSurface? _source;
    private AuditQuery? _query;
    private long _generation;
    private bool _again;
    private bool _refresh;
    private bool _disposed;
    private bool Reading { get; set; }

    private void Refresh()
    {
        _refresh = true;
        Read();
    }

    private void QueueRead(AuditQuery query)
    {
        IOperatorSurface source = Surface;
        bool changed = !ReferenceEquals(_source, source) || _query != query;
        if (!changed && !_refresh)
        {
            return;
        }
        _refresh = false;
        if (changed)
        {
            _generation++;
            _source = source;
            _query = query;
            Found = null;
            Said = string.Empty;
        }
        if (Reading)
        {
            _again = true;
            return;
        }
        Reading = true;
        _reading = OpenAsync(new GatedOperator(source, Role, Audited), query, _generation);
    }

    private async Task OpenAsync(IOperatorSurface source, AuditQuery query, long generation)
    {
        try
        {
            (AuditRead? read, string? refusal) = await Task.Run(() =>
            {
                _ = source.TryAudit(query, null, out AuditRead? found, out string? refused);
                return (found, refused);
            });
            if (!_disposed && generation == _generation)
            {
                Found = read;
                Said = refusal ?? string.Empty;
            }
        }
        catch (Exception unread) when (unread is IOException or InvalidOperationException)
        {
            if (!_disposed && generation == _generation)
            {
                Found = null;
                Said = $"The selected cluster's audit could not be read: {unread.Message}";
            }
        }
        finally
        {
            Reading = false;
            if (!_disposed)
            {
                if (_again)
                {
                    _again = false;
                    _refresh = true;
                    Read();
                }
                StateHasChanged();
            }
        }
    }

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        if (disposing) { _disposed = true; }
        base.Dispose(disposing);
    }

    /// <inheritdoc />
    public async ValueTask DisposeAsync()
    {
        Dispose();
        await _reading.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
    }
}
