using Xmip.Abi.Operate;
using Xmip.Gui.Surface;
using Xmip.Operate;

namespace Xmip.Gui.Components;

public partial class TopologyGraph
{
    private sealed record Flow(
        string Id, int Band, int Number, int Count, bool Reverse, int Radius,
        bool Replication = false)
    {
        public string Duration => Replication ? "5s" : Motion.Duration(Band);

        public string Begin => Replication && Number == 1 ? "-2.5s" : Motion.Begin(Band, Number);
    }

    // A shared storage line retains each measured direction. Configured
    // logical routes with no attributed traffic remain still.
    private List<Flow> Flows(RenderedLink link)
    {
        List<Flow> flows = [];
        if (link.Link.Relation == TopologyRelation.CopiesTo)
        {
            if (Motion.Count(link.Link) > 0)
            {
                for (int pulse = 0; pulse < 2; pulse++)
                {
                    flows.Add(new($"{link.Link.Id}:{pulse}", 1, pulse, 2, false,
                        Motion.Radius(link.Link), Replication: true));
                }
            }
            return flows;
        }
        if (link.FromBoundary)
        {
            // At most one pulse in each direction. Replication is a separate link.
            foreach (IGrouping<TopologyRelation, CommunicationLink> direction in link.Members
                .Where(member => Motion.Count(member) > 0).GroupBy(member => member.Relation))
            {
                bool read = direction.Key == TopologyRelation.HandsWorkTo;
                int band = Motion.Band(direction.Sum(member => member.Rate));
                flows.Add(new(direction.Key.ToString(), band, 0, 1, read,
                    Motion.Radius(direction.First())));
            }
            return flows;
        }
        IEnumerable<CommunicationLink> members = link.StorageAccess ? link.Members : [link.Link];
        foreach (CommunicationLink member in members)
        {
            int count = Motion.Count(member);
            int band = LinkBand(member);
            bool reversed = link.StorageAccess && member.From != link.Link.From;
            for (int pulse = 0; pulse < count; pulse++)
            {
                flows.Add(new($"{member.Id}:{pulse}", band, pulse, count,
                    Motion.Back(member, pulse) ^ reversed,
                    Motion.Radius(member)));
            }
        }
        return flows;
    }

    private static double Along(Flow flow)
    {
        double along = Motion.Along(flow.Number, flow.Count);
        return flow.Reverse ? 1D - along : along;
    }
}
