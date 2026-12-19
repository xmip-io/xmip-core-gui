using Microsoft.AspNetCore.Components;
using Xmip.Operate;
using Xmip.Surface;

namespace Xmip.Gui.Pages;

public partial class Cluster
{
    private const string HistoryQuery = "history";

    [Inject]
    private NavigationManager HistoryNavigation { get; set; } = default!;

    private void ReadLifecycle()
    {
        WorkProcessInstanceList listed = Surface.WorkProcessInstances();
        IReadOnlyList<ArtifactEntry>? configured = _configuration.Views?
            .Of("work-process")?.Entries;
        HashSet<string>? names = configured is null ? null
            : [with(StringComparer.Ordinal), .. configured.Select(entry => entry.Name)];
        HashSet<string> nodes = [with(StringComparer.Ordinal), .. Nodes];
        WorkProcessInstances[] chosen = [.. listed.WorkProcesses.Where(process =>
            nodes.Contains(process.Node)
                && (names is null || names.Contains(process.WorkProcess)))];
        HashSet<string> present = [with(StringComparer.Ordinal), .. chosen
            .Where(process => process.Kind == "work-process")
            .Select(process => process.WorkProcess)];
        ProcessPopulationRecord[] populations = [.. listed.Populations.Where(population =>
            population.Cluster == Top
                && (names is null || names.Contains(population.WorkProcess)))];
        present.UnionWith(populations.Select(population => population.WorkProcess));
        if (names is not null && !names.IsSubsetOf(present))
        {
            Lifecycle = new WorkProcessInstanceQuery { Location = Top, Kind = "work-process" }
                .Lifecycle(WorkProcessInstanceList.Empty);
            return;
        }

        Lifecycle = new WorkProcessInstanceQuery { Location = Top, Kind = "work-process" }
            .Lifecycle(new WorkProcessInstanceList(chosen) { Populations = populations });
    }

    private void HistoryChanged(string? period)
    {
        HistoryNavigation.NavigateTo(HistoryNavigation.GetUriWithQueryParameter(
            HistoryQuery, string.IsNullOrEmpty(period) ? null : period), replace: true);
    }
}
