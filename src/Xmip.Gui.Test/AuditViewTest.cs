using AngleSharp.Dom;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Xmip.Abi.Operate;
using Xmip.Gui.Pages;
using Xmip.Gui.Surface;
using Xmip.Surface;

namespace Xmip.Gui.Test;

/// <summary>
/// The Audit view (the owner, 2026-09-29: *the operation web needs an audit
/// view: audited entries in the clusters. Drill-down, sorting and
/// filtering*; ADR-0062, amendment of the same date). Rendered over an audit
/// file in the shape the capability writes it: a roll and a node of the test
/// cluster that declared their locations, a node of the second cluster
/// fixture's, and a cmdlet that declared none.
/// </summary>
public sealed class AuditViewTest : BunitContext
{
    private static readonly TestCluster s_names = TestCluster.Read();
    private static readonly string s_first = s_names.Name;
    private static readonly string s_receiver = s_names.WithRole("receiving");
    private static readonly string s_node = $"{s_names.Scope}/node/{s_receiver}";
    private static readonly string s_nodeProgram = $"xmip-system-test-{s_first}-node-{s_receiver}";
    private static readonly string s_rollProgram = $"xmip-system-test-{s_first}-roll";

    /// <summary>The second cluster, as its fixture's publication names it.</summary>
    private static readonly string s_second = ClusterSurfaces.NameOf(new SnapshotOperator(
        Path.Combine(AppContext.BaseDirectory, "Fixture", "cluster-cl2.xmip")));

    /// <summary>The machine the records were written on.</summary>
    private static readonly string s_host = Environment.MachineName.ToLowerInvariant();

    private readonly ProgramAudit _records;
    private readonly TestFolder _directory = new("gui-audit");

    public AuditViewTest()
    {
        string sender = s_names.WithRole("sending");
        _records = new ProgramAudit("Xmip.Gui.Test", _directory.Path);
        File.WriteAllText(
            _directory.Inside("audit.toml"),
            Record("01", "2026-09-29T10:00:01.000000000Z", s_rollProgram,
                s_names.Scope, "start", "Begin", "Information", null)
            + Record("02", "2026-09-29T10:00:02.000000000Z", s_nodeProgram,
                s_node, "start", "Begin", "Information", null)
            + Record("03", "2026-09-29T10:00:03.000000000Z", s_nodeProgram,
                s_node, "publish", "Failure", "Error", "could not write")
            + Record("04", "2026-09-29T10:00:04.000000000Z",
                $"xmip-system-test-{s_second}-node-{sender}",
                $"{ScopeTree.Root}{s_second}/node/{sender}", "start", "Begin", "Information", null)
            + Record("05", "2026-09-29T10:00:05.000000000Z", "Xmip", null,
                "Start-XmipTest", "Begin", "Warning", null));

        string fixture = Path.Combine(AppContext.BaseDirectory, "Fixture", "cluster.xmip");
        Services.AddSingleton(_ => ClusterSurfaces.Over(new AskingSnapshot(fixture)
        {
            AuditSource = _records,
        }));
        Services.AddSingleton(_ => new RoleContext(Role.Operator, RoleAssignment.ProcessCaller()));
        string host = Directory.CreateDirectory(_directory.Inside("host")).FullName;
        Services.AddSingleton(new ProgramAudit("Xmip.Gui.Test", host));
    }

    internal static string Record(
        string id, string at, string program, string? location, string action,
        string phase, string severity, string? message)
    {
        return "[[record]]\n"
            + $"audit_id = \"{id}\"\nat = \"{at}\"\nprogram = \"{program}\"\n"
            + $"host = \"{s_host}\"\nprocess = \"42\"\n"
            + (location is null ? string.Empty : $"location = \"{location}\"\n")
            + $"action = \"{action}\"\nphase = \"{phase}\"\nseverity = \"{severity}\"\n"
            + (message is null ? string.Empty : $"message = \"{message}\"\n")
            + "[record.properties]\n\"stress\" = \"normal\"\n\n";
    }

    /// <inheritdoc />
    protected override async ValueTask DisposeAsyncCore()
    {
        await base.DisposeAsyncCore();
        _directory.Dispose();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void UnauthorisedBrowserCannotReadClusterAuditAsTheHost(bool observer)
    {
        Services.AddSingleton(_ => observer
            ? new RoleContext(Role.Observer, RoleAssignment.ProcessCaller())
            : new RoleContext(Role.Operator, null));
        IRenderedComponent<Audit> page = At("/reports/audit");
        Assert.Empty(page.FindAll("a.audit-row"));
        Assert.Empty(page.FindAll(".audit-file"));
        Assert.NotEmpty(page.FindAll(".audit-said"));
    }

    private IRenderedComponent<Audit> At(string address)
    {
        Services.GetRequiredService<NavigationManager>().NavigateTo(address);
        IRenderedComponent<Audit> page = Render<Audit>();
        page.WaitForAssertion(() => Assert.Empty(page.FindAll(".audit-opening")));
        return page;
    }

    private static string[] Column(IRenderedComponent<Audit> page, string column)
    {
        return
        [
            .. page.FindAll($"a.audit-row .audit-{column}").Select(cell => cell.TextContent.Trim()),
        ];
    }

    private static string[] Groups(IRenderedComponent<Audit> page)
    {
        return [.. page.FindAll("a.audit-group .label").Select(label => label.TextContent.Trim())];
    }

    [Fact]
    public void VerificationDoesNotIncludeTheOperationsHostsUnlocatedWriter()
    {
        // ADR-0070 clause 5: a record this program makes is chained, the
        // fixture's hand-written ones carry no chain and stand in none.
        Services.GetRequiredService<ProgramAudit>()
            .Record("start", AuditPhase.Begin, AuditSeverity.Information);

        IRenderedComponent<Audit> plain = At("/reports/audit");
        Assert.Empty(plain.FindAll(".audit-chain"));
        Assert.Contains("verify=yes", plain.Find("a.audit-verify").GetAttribute("href"),
            StringComparison.Ordinal);

        IRenderedComponent<Audit> verified = At("/reports/audit?verify=yes");
        Assert.Empty(verified.FindAll(".audit-chain"));
        Assert.Empty(verified.FindAll(".audit-fragment"));
    }

    [Fact]
    public void VerifySaysAWriteLeftUnfinishedApartFromTheChainsAndSealedOnceAppended()
    {
        // ADR-0070 clause 5, built 2026-10-12: the next append seals an
        // interrupted record, which is in no chain.
        File.AppendAllText(_directory.Inside("audit.toml"), "[[record]]\naudit_id = \"0");

        IRenderedComponent<Audit> open = At("/reports/audit?verify=yes");
        Assert.StartsWith("UNFINISHED: ",
            open.Find(".audit-fragment.unfinished").TextContent.Trim(), StringComparison.Ordinal);

        _records.Record("start", AuditPhase.Begin, AuditSeverity.Information);
        IRenderedComponent<Audit> sealedPage = At("/reports/audit?verify=yes");
        Assert.StartsWith("FAILED: ",
            sealedPage.Find(".audit-fragment.sealed").TextContent.Trim(),
            StringComparison.Ordinal);
        Assert.Empty(sealedPage.FindAll(".audit-chain"));
    }

    [Fact]
    public void TheTopIsTheSelectedClusterNewestFirst()
    {
        IRenderedComponent<Audit> page = At("/reports/audit");

        Assert.Equal([s_receiver, s_rollProgram], Groups(page));
        Assert.Equal(["03", "02", "01"], Ids(page));
        Assert.Contains("3 of 5 record(s)", page.Find(".audit-count").TextContent,
            StringComparison.Ordinal);
        // A snapshot read here: the audit shown is the cluster's machine's.
        Assert.Empty(page.FindAll(".audit-said"));
    }

    [Fact]
    public void AClusterOnAnotherMachineIsReadThroughItsOwnAuditSource()
    {
        // Read from what the surface says of where its cluster runs, never
        // from its kind (IOperatorSurface.Elsewhere; ADR-0052, amendment
        // 2026-12-09): until then the view asked whether it was a remote one.
        const string Elsewhere =
            "the cluster in view is read from node.example:5443, another machine";
        string fixture = Path.Combine(AppContext.BaseDirectory, "Fixture", "cluster.xmip");
        Services.AddSingleton(_ => ClusterSurfaces.Over(
            new AskingSnapshot(fixture)
            {
                Elsewhere = Elsewhere,
                AuditSource = _records,
            }));

        IRenderedComponent<Audit> page = At("/reports/audit");

        Assert.Empty(page.FindAll(".audit-said"));
        Assert.Equal(["03", "02", "01"], Ids(page));
    }

    [Fact]
    public void AClusterDrillsToItsNodesAndANodeToItsPrograms()
    {
        IRenderedComponent<Audit> cluster = At(
            "/reports/audit?location=" + Uri.EscapeDataString(s_names.Scope));
        Assert.Equal([s_receiver, s_rollProgram], Groups(cluster));
        Assert.Equal([s_receiver, s_receiver, "—"], Column(cluster, "node"));
        Assert.Equal(
            ScopeLink.Audit(new AuditQuery { Location = s_node }),
            cluster.Find("a.audit-group").GetAttribute("href"));

        IRenderedComponent<Audit> node =
            At("/reports/audit?location=" + Uri.EscapeDataString(s_node));
        Assert.Equal([s_nodeProgram], Groups(node));
        Assert.Equal(
            ["reports", "audit", $"cluster {s_first}", $"node {s_receiver}"],
            node.FindAll(".crumbs .crumb-btn").Select(crumb => crumb.TextContent.Trim()));
    }

    [Fact]
    public void TheAuditIsAReportAndStandsUnderTheReports()
    {
        // The owner, 2026-12-08: *Audit should only be under Reports, it is
        // a Report of type* (ADR-0052, amendment of that date). Its address
        // is under the Reports', written in one place, with no other; its
        // first crumb is the Reports, the second the Audit's top.
        Assert.Equal(
            ["/reports/audit"],
            typeof(Audit).GetCustomAttributes(typeof(RouteAttribute), false)
                .Cast<RouteAttribute>().Select(route => route.Template));
        Assert.Equal("/reports/audit", ScopeLink.Audit(new AuditQuery()));

        IRenderedComponent<Audit> page = At("/reports/audit?severity=error");
        IElement[] crumbs = [.. page.FindAll(".crumbs .crumb-btn")];
        Assert.Equal(["reports", "audit", $"cluster {s_first}"],
            crumbs.Select(crumb => crumb.TextContent.Trim()));
        Assert.Equal(ScopeLink.Reports(), crumbs[0].GetAttribute("href"));
        Assert.Equal(
            ScopeLink.Audit(new AuditQuery { Severity = "error" }), crumbs[1].GetAttribute("href"));
        Assert.Equal(
            ScopeLink.Audit(new AuditQuery { Location = s_names.Scope }),
            page.Find("a.audit-clear").GetAttribute("href"));
    }

    [Fact]
    public void ARecordOpensWholeWithEveryProperty()
    {
        IRenderedComponent<Audit> page = At("/reports/audit?record=03");

        IElement detail = page.Find(".audit-detail");
        Assert.Contains("could not write", detail.TextContent, StringComparison.Ordinal);
        Assert.Contains(s_node, detail.TextContent, StringComparison.Ordinal);
        Assert.Contains("stress", detail.TextContent, StringComparison.Ordinal);
        Assert.Empty(page.FindAll("a.audit-row"));
    }

    [Fact]
    public void AHeadSortsByItsColumnAndAgainTheOtherWay()
    {
        IRenderedComponent<Audit> page = At("/reports/audit?sort=severity&order=descending");

        Assert.Equal("Error", Column(page, "severity")[0]);
        IElement head = page.Find("a.audit-sort.sorted");
        Assert.Equal("descending", head.GetAttribute("aria-sort"));
        Assert.Equal(
            ScopeLink.Audit(new AuditQuery
            {
                Sort = "severity",
                Order = "ascending",
                Location = s_names.Scope,
            }),
            head.GetAttribute("href"));
    }

    [Fact]
    public void TheCategoryFiltersBeforePagingAndKeepsTheSelectedCluster()
    {
        IRenderedComponent<Audit> page = At("/reports/audit?category=Message%20Flow");
        Assert.Equal(["03"], Ids(page));
        Assert.Contains("Event Subscription", page.Find(".audit-filters").TextContent);
    }

    [Fact]
    public void ThePatternSeverityAndTimeNarrowAndTheAddressReproducesThem()
    {
        IRenderedComponent<Audit> patterned =
            At($"/reports/audit?pattern={Uri.EscapeDataString($"{s_first}/node/")}*");
        Assert.Equal(["03", "02"], Ids(patterned));

        IRenderedComponent<Audit> severe = At("/reports/audit?severity=error");
        Assert.Equal(["03"], Ids(severe));

        IRenderedComponent<Audit> timed = At(
            "/reports/audit?from=2026-09-29T10:00:02&to=2026-09-29T10:00:04");
        Assert.Equal(["03", "02"], Ids(timed));
    }

    [Fact]
    public void AQueryTheCapabilityRefusesIsSaidInItsWords()
    {
        IRenderedComponent<Audit> page = At("/reports/audit?sort=color");

        IElement said = page.Find(".audit-said.refused");
        Assert.StartsWith("REFUSED", said.TextContent.Trim(), StringComparison.Ordinal);
    }

    private static string[] Ids(IRenderedComponent<Audit> page)
    {
        return
        [
            .. page.FindAll("a.audit-row").Select(row =>
                (row.GetAttribute("href") ?? string.Empty).Split("record=")[1].Split('&')[0]),
        ];
    }
}
