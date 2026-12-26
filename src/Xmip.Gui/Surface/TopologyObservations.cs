using Xmip.Abi.Operate;
using Xmip.Operate;
using Xmip.Surface;

namespace Xmip.Gui.Surface;

/// <summary>Decorate a configured map with current, explicitly available
/// observations.</summary>
public static class TopologyObservations
{
    /// <summary>Retain the layout without treating historical samples as current.</summary>
    public static TopologySnapshot Ended(TopologySnapshot map)
    {
        ArgumentNullException.ThrowIfNull(map);
        return map with
        {
            Paths = null,
            Nodes = [.. map.Nodes.Select(node => node with
            {
                State = HealthState.Paused, Load = 0, HasLoad = false, Activity = 0,
                Standing = string.Empty, HasFailure = false, Evidence = "Test ended",
            })],
            Links = [.. map.Links.Select(link => link with
            {
                State = HealthState.Paused, Volume = 0, Rate = 0, Attempts = 0,
                LatencyMilliseconds = 0, Progress = 0, HasJourneyRate = false,
                HasStreamRate = false, PayloadBytes = null, PayloadRate = null,
                Evidence = "Test ended",
            })],
        };
    }

    private static bool Measured(ScopeIndex? index, TopologyNode node)
    {
        if (index is null || node.Kind != TopologyNodeKind.Node)
        {
            return false;
        }

        string scope = $"{node.Scope}/pressure";
        return index.Measure(scope, Counted.ThreadsMost)?.Value > 0
            || index.Measure(scope, Counted.PlacesMost)?.Value > 0
            || index.Measure(scope, Counted.HeldBytesMost)?.Value > 0;
    }

    /// <summary>Neither a missing observation nor a failed connection removes a route.</summary>
    public static TopologySnapshot Over(
        TopologySnapshot configured, TopologySnapshot observed, bool available,
        ScopeIndex? index = null)
    {
        ArgumentNullException.ThrowIfNull(configured);
        ArgumentNullException.ThrowIfNull(observed);
        Dictionary<string, TopologyNode> nodes = observed.Nodes.DistinctBy(node => node.Id)
            .ToDictionary(node => node.Id, StringComparer.Ordinal);
        Dictionary<string, CommunicationLink> links = observed.Links.DistinctBy(link => link.Id)
            .ToDictionary(link => link.Id, StringComparer.Ordinal);
        Dictionary<string, TopologyNode> design = configured.Nodes
            .ToDictionary(node => node.Id, StringComparer.Ordinal);
        HealthState State(string id)
        {
            while (design.TryGetValue(id, out TopologyNode? node))
            {
                if (node.Kind == TopologyNodeKind.Cluster)
                {
                    break;
                }

                if (nodes.TryGetValue(id, out TopologyNode? live)
                    && live.State == HealthState.Done)
                {
                    return HealthState.Done;
                }

                if (node.ParentId is not { } parent)
                {
                    break;
                }

                id = parent;
            }

            return HealthState.Paused;
        }

        return configured with
        {
            Source = observed.Source,
            Observed = observed.Observed,
            Paths = available ? observed.Paths : null,
            Nodes = [.. configured.Nodes.Select(node =>
                available && nodes.TryGetValue(node.Id, out TopologyNode? live)
                    ? node with
                    {
                        State = live.State,
                        Load = live.Load,
                        HasLoad = live.Load > 0 || Measured(index, live),
                        Activity = live.Activity,
                        Evidence = live.Evidence,
                        Origin = TopologyOrigin.Both,
                        Standing = live.Standing,
                        HasFailure = index?.Worst(live.Scope)?.State == HealthState.Done,
                    }
                    : node with { State = available ? State(node.Id) : HealthState.Paused })],
            Links = [.. configured.Links.Select(link =>
                available && links.TryGetValue(link.Id, out CommunicationLink? live)
                    ? link.IsWitnessExchange && (State(link.From) == HealthState.Done
                        || State(link.To) == HealthState.Done)
                        ? live with
                        {
                            From = link.From,
                            To = link.To,
                            State = HealthState.Done,
                            Rate = 0,
                        }
                        : live with { From = link.From, To = link.To }
                    : link with
                    {
                        State = available && (State(link.From) == HealthState.Done
                            || State(link.To) == HealthState.Done)
                                ? HealthState.Done : HealthState.Paused,
                        HasJourneyRate = false,
                        HasStreamRate = false,
                        PayloadBytes = null,
                        PayloadRate = null,
                        Evidence = "Configured route; current traffic observation unavailable.",
                    })],
        };
    }
}
