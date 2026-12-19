using System.Diagnostics;
using Microsoft.AspNetCore.Components;
using Xmip.Gui.Surface;
using Xmip.Surface;

namespace Xmip.Gui.Components;

/// <summary>Some or all parameter choices, each opened through the host's
/// existing Report contract, with separate results and progress.</summary>
public sealed partial class ReportSelection : IAsyncDisposable
{
    /// <summary>The runtime's Report and its parameter choices.</summary>
    [Parameter, EditorRequired]
    public required ReportEntry Entry { get; set; }

    /// <summary>The single choice named by the current address.</summary>
    [Parameter]
    public string? Choice { get; set; }

    /// <summary>The node a run opens on.</summary>
    [Parameter]
    public string? Node { get; set; }

    /// <summary>The cluster carried by the single-choice links.</summary>
    [Parameter]
    public Carry? Carried { get; set; }

    /// <summary>Open one choice; null where the host has no configuration.</summary>
    [Parameter]
    public ReportProbeAsync? ProbeAsync { get; set; }

    private HashSet<string> Selected { get; } = [with(StringComparer.Ordinal)];
    private List<(string Choice, ReportProbed? Report, string? Refusal)> Results { get; } = [];
    private bool Running { get; set; }
    private int Planned { get; set; }
    private Stopwatch Elapsed { get; } = new();
    private string? _at;
    private bool _disposed;
    private bool Stopped { get; set; }
    private CancellationTokenSource? _stop;
    private Task _run = Task.CompletedTask;

    /// <summary>Navigation ends the run before another choice is opened.</summary>
    public async ValueTask DisposeAsync()
    {
        _disposed = true;
        await StopAsync().ConfigureAwait(false);
        await _run.ConfigureAwait(false);
        _stop?.Dispose();
    }

    private string RunSaid => ProbeAsync is null
        ? "This host needs the cluster configuration before it can run selected reports"
        : "Run each selected choice and keep a separate result; nothing is changed";

    private string Remaining => Results.Count == 0
        ? "starting"
        : $"about {SecondsLeft:0.#} s left";

    private double SecondsLeft =>
        Elapsed.Elapsed.TotalSeconds / Results.Count * (Planned - Results.Count);

    /// <inheritdoc />
    protected override void OnParametersSet()
    {
        string at = $"{Entry.Name}\n{Node}\n{Choice}";
        if (_at == at)
        {
            return;
        }

        _at = at;
        Clear();
        Results.Clear();
        Planned = 0;
        if (Choice is not null && Entry.Parameter?.Choices.Contains(Choice) is true)
        {
            Selected.Add(Choice);
        }
    }

    private void Pick(string choice, bool picked)
    {
        if (picked)
        {
            Selected.Add(choice);
        }
        else
        {
            Selected.Remove(choice);
        }
    }

    private void SelectAll() => Selected.UnionWith(Entry.Parameter?.Choices ?? []);
    private void Clear() => Selected.Clear();

    private Task RunAsync()
    {
        if (Running || ProbeAsync is not { } probe || Entry.Parameter is not { } parameter)
        {
            return Task.CompletedTask;
        }

        string[] chosen = [.. parameter.Choices.Where(Selected.Contains)];
        _stop?.Dispose();
        _stop = new CancellationTokenSource();
        _run = RunChosenAsync(probe, chosen, _stop.Token);
        return _run;
    }

    private Task StopAsync() => _stop?.CancelAsync() ?? Task.CompletedTask;

    private async Task RunChosenAsync(
        ReportProbeAsync probe,
        string[] chosen, CancellationToken cancellationToken)
    {
        Results.Clear();
        Planned = chosen.Length;
        Running = true;
        Stopped = false;
        Elapsed.Restart();
        try
        {
            foreach (string choice in chosen)
            {
                if (_disposed || cancellationToken.IsCancellationRequested)
                {
                    break;
                }

                (ReportProbed? report, string? refusal) = await probe(choice, cancellationToken);
                if (_disposed || (report is null && refusal is null))
                {
                    break;
                }
                Results.Add((choice, report, refusal));
                StateHasChanged();
            }
        }
        finally
        {
            Running = false;
            Stopped = cancellationToken.IsCancellationRequested;
            Elapsed.Stop();
            if (!_disposed)
            {
                StateHasChanged();
            }
        }
    }
}
