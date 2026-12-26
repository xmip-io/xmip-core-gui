using System.Reflection;
using AngleSharp.Dom;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Xmip.Abi.Operate;
using Xmip.Gui.Components;
using Xmip.Gui.Pages;
using Xmip.Gui.Surface;
using Xmip.Surface;

namespace Xmip.Gui.Test;

/// <summary>
/// The status bar at the window's foot (ADR-0052, amendment 2026-11-25; the
/// owner, the same day: "that should be on a status bar at the bottom of the
/// page"): every view, drawn in the one frame both hosts draw, stands over one
/// bar that says the cluster, where the records come from and what the run
/// was started with. Identity, rights and preferences are in the top-right
/// Me menu since 2026-12-15. These facts appear once in their owning surface.
/// Over the surface library's cluster fixture.
/// </summary>
public sealed class StatusBarTest : BunitContext
{
    private static readonly TestCluster s_names = TestCluster.Read();
    private static readonly string s_receiver = s_names.WithRole("receiving");
    private static readonly string s_processor = s_names.WithRole("work-processing");
    private static readonly string s_sender = s_names.WithRole("sending");

    private static readonly string s_run =
        $"RoundTrip · {s_names.Name} · nodes {s_receiver}=receiving "
        + $"{s_processor}=work-processing+sending {s_sender}=sending · Node capabilities "
        + $"{s_receiver}=online · normal";

    // Every view a host routes to.
    private static readonly Type[] s_views =
    [
        .. typeof(Cluster).Assembly.GetTypes().Where(type =>
            type.IsSubclassOf(typeof(ClusterView))
            && type.GetCustomAttribute<RouteAttribute>() is not null),
    ];

    // Made here; the store's file beneath it is the store's to make.
    private readonly TestFolder _folder = new("status");

    private readonly RoleContext _role = new(Role.Observer, RoleAssignment.ProcessCaller());

    public StatusBarTest()
    {
        string fixture = Path.Combine(AppContext.BaseDirectory, "Fixture", "cluster.xmip");
        Services.AddSingleton(_ => ClusterSurfaces.Over(new SnapshotOperator(fixture)));
        Services.AddSingleton(_role);
        Services.AddSingleton(new ProgramAudit("Xmip.Gui.Test", Unacted.Audit));
        Services.AddSingleton<TimeProvider>(new FakeTimeProvider());
        Services.AddSingleton<IPreferenceStore>(
            new PreferenceFile(_folder.Inside(PreferenceFile.Name)));
    }

    [Fact]
    public void OverdueMessagesAlertOperatorsUntilTheNextClearPublication()
    {
        TestCluster cluster = TestCluster.Read();
        ScriptedSurface surface = new()
        {
            Conditions =
            [
                new($"{cluster.NodeScope(0)}/OperatorFault/DMQ", HealthState.Done, 90,
                    "Unmatched Message", DateTimeOffset.UnixEpoch),
                new($"{cluster.NodeScope(1)}/OperatorFault/WorkProcess", HealthState.Done, 90,
                    "Suspended Message", DateTimeOffset.UnixEpoch),
            ],
        };
        Services.AddSingleton(_ => ClusterSurfaces.Over(surface));
        IRenderedComponent<StatusBar> bar = Render<StatusBar>();
        Assert.Equal(2, bar.FindAll("[role=alert] a").Count);
        Assert.Contains("Unmatched Message", bar.Markup, StringComparison.Ordinal);
        Assert.Contains("Suspended Message", bar.Markup, StringComparison.Ordinal);
        surface.Conditions = [];
        bar.Render();
        Assert.Empty(bar.FindAll("[role=alert]"));
        Assert.Empty(surface.Acts);
    }

    [Fact]
    public void EveryViewStandsOverOneStatusBarThatSaysWhatItStandsOn()
    {
        // Every shared destination uses the same frame and status bar;
        // the host-only administration tools are separate routes.
        string[] routes =
        [
            .. NavigationMenu.All.SelectMany(menu => menu.Destinations)
                .Where(entry => !entry.HostOnly)
                .Select(entry => entry.Href.Split('?')[0]).Distinct(),
        ];
        Assert.Equal(
            routes.Order(StringComparer.Ordinal),
            s_views.Select(view => view.GetCustomAttribute<RouteAttribute>()!.Template)
                .Order(StringComparer.Ordinal));

        foreach (Type view in s_views)
        {
            IRenderedComponent<Frame> page = Render<Frame>(parameters => parameters
                .AddChildContent(Alone(view)));
            IElement bar = Assert.Single(page.FindAll("footer.status-bar"));

            Assert.Equal("contentinfo", bar.GetAttribute("role"));
            Assert.Equal(
                ["cluster", "source", "run"],
                bar.QuerySelectorAll("dt").Select(term => term.TextContent.Trim()));
            Assert.Equal(s_names.Name, Fact(bar, "cluster"));
            Assert.StartsWith("SNAPSHOT — ", Fact(bar, "source"), StringComparison.Ordinal);
            Assert.Equal(s_run, Fact(bar, "run"));
        }
    }

    [Fact]
    public void PublicationFactsStayBelowAndIdentityMovesToMe()
    {
        string source = Render<StatusBar>().Find(".status-source").TextContent.Trim();
        Assert.NotNull(_role.Who);

        foreach (Type view in s_views)
        {
            string markup = Render(Alone(view)).Markup;

            Assert.DoesNotContain("status-bar", markup, StringComparison.Ordinal);
            Assert.DoesNotContain(s_run, markup, StringComparison.Ordinal);
            Assert.DoesNotContain(source, markup, StringComparison.Ordinal);
        }

        string nav = Render<TopNav>().Markup;
        Assert.Contains(_role.Who, nav, StringComparison.Ordinal);
        Assert.Contains("Me", nav, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(Role.Observer)]
    [InlineData(Role.Operator)]
    [InlineData(Role.Developer)]
    [InlineData(Role.Administrator)]
    public void MeShowsTheAssignedRoleAndACallerNothingProvedIsSaidSo(Role assigned)
    {
        using BunitContext unproven = new();
        unproven.Services.AddSingleton(Services.GetRequiredService<ClusterSurfaces>());
        unproven.Services.AddSingleton(_ => new RoleContext(assigned, null));
        unproven.Services.AddSingleton(Services.GetRequiredService<IPreferenceStore>());

        IElement bar = unproven.Render<MeMenu>(parameters => parameters
            .Add(menu => menu.Open, true)).Find(".settings-panel");

        Assert.Equal("nobody proven", bar.QuerySelector(".me-who")!.TextContent.Trim());
        Assert.Equal(assigned.ToString(), bar.QuerySelector(".me-role")!.TextContent.Trim());
        Assert.Equal("Me", bar.QuerySelector("#settings-title")!.TextContent.Trim());
        Assert.Equal(4, bar.QuerySelectorAll(".me-rights li").Length);
        Assert.DoesNotContain("allowed", bar.QuerySelector(".me-rights")!.TextContent,
            StringComparison.Ordinal);
        Assert.True(bar.QuerySelector(".me-rights button")!.HasAttribute("disabled"));
        Assert.Equal(
            assigned.Describe(), bar.QuerySelector(".me-role")!.GetAttribute("title"));
    }

    [Fact]
    public void MeShowsTheProvenIdentityAndCurrentEffectiveRights()
    {
        IElement menu = Render<MeMenu>(parameters => parameters
            .Add(shown => shown.Open, true)).Find(".settings-panel");

        Assert.Equal(_role.Who, menu.QuerySelector(".me-who")!.TextContent.Trim());
        Assert.Equal("Observer", menu.QuerySelector(".me-role")!.TextContent.Trim());
        Assert.Contains("Operate cluster — not granted", menu.TextContent,
            StringComparison.Ordinal);
        Assert.Contains("Configure cluster — not granted", menu.TextContent,
            StringComparison.Ordinal);
        Assert.DoesNotContain("No identity has been proven", menu.TextContent,
            StringComparison.Ordinal);
    }

    [Fact]
    public void TheBarIsFixedAtTheFootAndTheFrameKeepsItsHeightClearBeneathTheView()
    {
        const string Height = "calc(var(--status-bar) + env(safe-area-inset-bottom))";

        // The bar's one height is what the frame leaves clear at its foot, so
        // the end of a page is never behind the bar; painted by the tokens
        // alone, never a written color and never the brand.
        CssRule bar = Assert.Single(
            Stylesheet.Gui.For(".status-bar"), rule => rule.Says("position", "fixed"));
        Assert.True(bar.Says("bottom", "0"));
        Assert.True(bar.Says("height", Height));
        Assert.All(bar.Declarations, declared =>
        {
            string said = $"{declared.Property}: {declared.Value}";

            Assert.DoesNotMatch("#[0-9a-fA-F]{3,8}\\b", said);
            Assert.DoesNotContain("--brand", said, StringComparison.Ordinal);
            Assert.DoesNotContain("--accent", said, StringComparison.Ordinal);
        });
        Assert.True(Stylesheet.Gui.Says(".themed", "padding-bottom", Height));
    }

    /// <inheritdoc />
    protected override async ValueTask DisposeAsyncCore()
    {
        await base.DisposeAsyncCore();
        _role.Dispose();
        _folder.Dispose();
    }

    // A view by its type, with nothing around it.
    private static RenderFragment Alone(Type view)
    {
        return builder =>
        {
            builder.OpenComponent(0, view);
            builder.CloseComponent();
        };
    }

    private static string Fact(IElement bar, string name)
    {
        return bar.QuerySelector($".status-{name}")!.TextContent.Trim();
    }
}
