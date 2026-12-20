using Bunit;
using System.Text.Json;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Xmip.Abi.Operate;
using Xmip.Gui.Pages;
using Xmip.Gui.Surface;
using Xmip.Operate;
using Xmip.Surface;

namespace Xmip.Gui.Test;

/// <summary>Operator credentials are not part of the cluster's message path.</summary>
public sealed class OperatorNodeDisplayTest : BunitContext
{
    private static readonly TestCluster s_fixture = TestCluster.Read();
    private static string Operator => s_fixture.WithRole("operational");
    private static string Control => s_fixture.WithRole("receiving");

    [Fact]
    public void HidingAnObserverDoesNotHideItsClusterPopulationFacts()
    {
        DisplaySurface surface = Register("monitoring");
        using JsonDocument facts = JsonDocument.Parse("""
            {"definition":"configured","observed_unix_nanos":1,"since_unix_nanos":1,
             "complete":true,"history_complete":true,"active":7,"running":2,
             "waiting":4,"suspended":1,"dismissed":0,"history":[]}
            """);
        surface.Instances = new WorkProcessInstanceList([])
        {
            Populations = [new(surface.Root() + $"/node/{Control}", surface.Root(), "Orders",
                facts.RootElement.Clone())],
        };
        IRenderedComponent<Cluster> page = Render<Cluster>();
        Assert.Equal("7 active", page.FindAll("section.stages .value")[1].TextContent.Trim());
        Assert.DoesNotContain(Control, page.Find("section.nodes").TextContent);
    }

    [Theory]
    [InlineData("operational")]
    [InlineData("monitoring")]
    [InlineData("operational+monitoring")]
    public void MonitorOmitsOperationNodesAndTheirHealthFromEveryDrill(string roles)
    {
        DisplaySurface surface = Register(roles);
        IRenderedComponent<Cluster> page = Render<Cluster>();

        Assert.Equal([Operator, "store"], page.FindAll("section.nodes a.scope")
            .Select(link => link.TextContent.Trim()));
        Assert.Contains("2 node(s)", page.Find("section.cluster .detail").TextContent);
        Assert.Equal("fine", page.Find("section.cluster .state").TextContent.Trim());
        Assert.Empty(page.FindAll("section.list .row"));
        Assert.Equal("green", MonitorIndicator.Read(surface, s_fixture.Name).Color);

        Address("/monitor?scope=" + Uri.EscapeDataString(surface.Root() + "/node"));
        IRenderedComponent<Cluster> nodes = Render<Cluster>();
        Assert.DoesNotContain(Control, nodes.Find("section.drill").TextContent);
        Address("/monitor?scope=" + Uri.EscapeDataString($"{surface.Root()}/node/{Control}"));
        IRenderedComponent<Cluster> stale = Render<Cluster>();
        Assert.DoesNotContain(Control, stale.Find("section.drill").TextContent);

        // The source is intact: this is presentation, not membership or access.
        Assert.Contains(surface.Health(ScopeTree.Root), record =>
            record.Scope.EndsWith($"{Control}/capability", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("operational")]
    [InlineData("monitoring")]
    [InlineData("operational+monitoring")]
    public void TopologyOmitsOperationNodesTheirChildrenAndControlLinks(string roles)
    {
        Register(roles);
        IRenderedComponent<Topology> page = Render<Topology>();

        Assert.Equal([Operator, "store"], page.FindAll(".node-label")
            .Select(label => label.TextContent));
        Assert.Single(page.FindAll("g.topology-link"));
        Assert.DoesNotContain(Control, page.Find("section.topology-layout").TextContent);
        Assert.DoesNotContain(page.FindAll(".topology-legend .relation"), relation =>
            relation.TextContent.Contains("operate", StringComparison.OrdinalIgnoreCase)
            || relation.TextContent.Contains("monitor", StringComparison.OrdinalIgnoreCase));
    }

    private DisplaySurface Register(string roles)
    {
        DisplaySurface surface = new(roles);
        Services.AddSingleton(_ => ClusterSurfaces.Over(surface));
        Services.AddSingleton(_ => new RoleContext(Role.Observer, RoleAssignment.ProcessCaller()));
        Services.AddSingleton(new ProgramAudit("Xmip.Gui.Test", Unacted.Audit));
        Services.AddSingleton<TimeProvider>(new FakeTimeProvider());
        return surface;
    }

    [Theory]
    [InlineData("operational")]
    [InlineData("monitoring")]
    [InlineData("operational, monitoring")]
    public void ConfiguredOperationRolesStayHiddenWhenNoNodePublicationIsAvailable(string roles)
    {
        DisplaySurface configured = new(roles);
        ClusterDisplay display = new(new ScriptedSurface { IsAvailable = false });
        TopologySnapshot shown = display.Topology(configured.Topology());
        Assert.DoesNotContain(shown.Nodes, node => node.Label == Control);
        Assert.Contains(shown.Nodes, node => node.Label == Operator);
        Assert.DoesNotContain(shown.Links, link =>
            link.From == $"node/{Control}" || link.To == $"node/{Control}");
    }

    private void Address(string path) =>
        Services.GetRequiredService<NavigationManager>().NavigateTo(path);

    [Fact]
    public void LosingMonitoringDoesNotCloseDetailsOrChangeTheViewport()
    {
        DisplaySurface surface = Register("operational");
        IRenderedComponent<Topology> page = Render<Topology>();
        page.Find(".topology-details-toggle").Click();
        string? before = page.Find("svg").GetAttribute("viewBox");
        surface.IsAvailable = false;
        page.Render();
        Assert.Equal(before, page.Find("svg").GetAttribute("viewBox"));
        Assert.Equal("true", page.Find(".topology-details-toggle").GetAttribute("aria-expanded"));
        Assert.Contains("Monitoring unavailable", page.Find(".topology-notices").TextContent);
        Assert.Contains("open", page.Find(".topology-details").ClassList);
        surface.IsAvailable = true;
        page.Render();
        Assert.Equal(before, page.Find("svg").GetAttribute("viewBox"));
        Assert.Equal("true", page.Find(".topology-details-toggle").GetAttribute("aria-expanded"));
    }

    private sealed class DisplaySurface(string roles) : IOperatorSurface
    {
        public WorkProcessInstanceList Instances { get; set; } = WorkProcessInstanceList.Empty;

        public WorkProcessInstanceList WorkProcessInstances() => Instances;
        public bool IsAvailable { get; set; } = true;

        public string Source => "display regression";

        public string Root() => s_fixture.Scope;

        public IReadOnlyList<HealthRecord> Health(string scope) =>
        [
            .. new[]
            {
                Record($"{Control}/capability", $"declares {roles}; no Node capability",
                    HealthState.Stressed),
                Record($"{Operator}/capability", "declares receiving; no Node capability"),
                Record("store/capability", "declares storage; no Node capability"),
                new HealthRecord($"{s_fixture.Scope}/node", HealthState.Stressed, 10,
                    "console is stressed", DateTimeOffset.UnixEpoch),
            }.Where(record => ScopeTree.Beneath(record.Scope, scope)),
        ];

        public MeasurementRecord? Measure(string scope, Counted counted) => null;

        public string PauseScope(string scope, string who, HeldCaller? caller) => "unused";

        public string ResumeScope(string scope, HeldCaller? caller) => "unused";

        public TopologySnapshot Topology() => new(
            [
                new("cluster", null, s_fixture.Name, TopologyNodeKind.Cluster, Root(),
                    HealthState.Fine,
                    TopologyOrigin.Both, 0D, 0D, ""),
                Node(Control, roles), Node(Operator, "receiving"), Node("store", "storage"),
                new("child", $"node/{Control}", "console child", TopologyNodeKind.Stage, "",
                    HealthState.Fine, TopologyOrigin.Both, 0D, 0D, ""),
            ],
            [
                Link("control", Control, Operator, TopologyRelation.OperatesAndMonitors),
                Link("work", Operator, "store", TopologyRelation.WritesInto),
                Link("monitor", Operator, "store", TopologyRelation.Monitors),
            ], DateTimeOffset.UnixEpoch, Source);

        private static HealthRecord Record(
            string path, string evidence, HealthState state = HealthState.Fine) =>
            new($"{s_fixture.Scope}/node/{path}", state, 10, evidence, DateTimeOffset.UnixEpoch);

        private static TopologyNode Node(string name, string declared) => new(
            $"node/{name}", "cluster", name, TopologyNodeKind.Node,
                $"{s_fixture.Scope}/node/{name}",
            HealthState.Fine, TopologyOrigin.Both, 0D, 0D, "", declared);

        private static CommunicationLink Link(
            string id, string from, string to, TopologyRelation relation) => new(
            id, $"node/{from}", $"node/{to}", CommunicationPattern.SendReceive,
            TopologyOrigin.Configured, s_fixture.Name, HealthState.Fine,
                0, 0D, 0D, 0D, 0, "", relation);
    }
}
