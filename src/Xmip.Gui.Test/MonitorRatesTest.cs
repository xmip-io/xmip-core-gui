using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Xmip.Gui.Pages;
using Xmip.Surface;

namespace Xmip.Gui.Test;

/// <summary>Monitor activity scales its denominator, keeping totals in tooltips.</summary>
public sealed class MonitorRatesTest : BunitContext
{
    [Fact]
    public void CardsAndNodeRowsShowRatesFromDistinctPublications()
    {
        using TestFolder folder = new("monitor-rates");
        string file = folder.Inside("measured.xmip");
        TestCluster names = TestCluster.Read();
        string fixture = File.ReadAllText(Path.Combine(AppContext.BaseDirectory,
            "Fixture", "cluster.xmip"));
        string receive = $"{names.Scope}/node/{names.WithRole("receiving")}/ReceiveLocation/test";
        string process =
            $"{names.Scope}/node/{names.WithRole("work-processing")}/Subscription/test";
        string send = $"{names.Scope}/node/{names.WithRole("sending")}/SendPort/test";
        string Publication(ulong step)
        {
            (string Scope, string Kind, ulong Value)[] samples =
            [
                (receive, "streams", 100000UL + step),
                (receive, "messages", 200000UL + (step * 4)),
                (receive, "bytes", 300000UL + (step * 60000)),
                (process, "journeys", 400000UL + (step * 120000)),
                (send, "retrying", 10UL - step),
                (ScopeTree.NodeScope(send), "publisher_started_ns", step < 2 ? 10UL : 30UL),
                (send, "retry_attempts", 20UL + (step * 3)),
                (send, "retry_successes", 15UL + step),
                (send, "retry_oldest_ms", 7_000UL + (step * 1_000)),
                (send, "streams", 500000UL + (step * 2)),
                (send, "messages", 600000UL + (step * 3)),
                (send, "bytes", 700000UL + (step * 3000000)),
            ];
            return fixture + string.Concat(samples.Select(item =>
                $"\n[[counts]]\nscope = \"{item.Scope}\"\n"
                + $"counted = \"{item.Kind}\"\nvalue = {item.Value}\n"));
        }
        File.WriteAllText(file, Publication(0));
        FakeTimeProvider clock = new();
        using SnapshotOperator surface = new(file, clock);
        Services.AddSingleton(_ => ClusterSurfaces.Over(surface));
        Services.AddSingleton(_ => new RoleContext(Role.Observer, RoleAssignment.ProcessCaller()));
        Services.AddSingleton(new ProgramAudit("Xmip.Gui.Test", Unacted.Audit));
        Services.AddSingleton<TimeProvider>(clock);
        IRenderedComponent<Cluster> page = Render<Cluster>();
        Assert.Equal(["–", "Unavailable active", "–"],
            page.FindAll("section.stages .value").Select(value => value.TextContent.Trim()));

        Assert.Contains("10 waiting for retry", page.Markup);
        Assert.Contains("oldest 7 s", page.Find("section.stages").TextContent);
        Assert.DoesNotContain("retry attempts/", page.Markup);
        clock.Advance(TimeSpan.FromMinutes(1));
        File.WriteAllText(file, Publication(1));
        page.WaitForAssertion(() =>
        {
            Assert.Contains("9 waiting for retry", page.Markup);
            string cards = page.Find("section.stages").TextContent;
            Assert.Contains("oldest 8 s", cards);
            Assert.Contains("3 retry attempts/min", cards);
            Assert.Contains("1 successful retry/min", cards);
            Assert.Equal(["1 stream/min", "Unavailable active", "2 streams/min"],
                page.FindAll("section.stages .value").Select(value => value.TextContent.Trim()));
            Assert.Contains("4 messages/min",
                page.FindAll(".secondary-throughput")[0].TextContent);
            Assert.Contains("3 messages/min",
                page.FindAll(".secondary-throughput")[1].TextContent);
            Assert.Contains(
                English.ByteRate(1000), page.FindAll(".byte-throughput")[0].TextContent);
            Assert.Contains(
                English.ByteRate(50000), page.FindAll(".byte-throughput")[1].TextContent);
            Assert.Contains("1 stream/min", page.Find("section.nodes").TextContent);
        }, TimeSpan.FromSeconds(5));

        // A replacement sender can already have higher counters. Receive continues.
        clock.Advance(TimeSpan.FromMinutes(1));
        File.WriteAllText(file, Publication(2));
        page.WaitForAssertion(() =>
        {
            Assert.Equal(["1 stream/min", "Unavailable active", "–"],
                page.FindAll("section.stages .value").Select(value => value.TextContent.Trim()));
            Assert.Contains("8 waiting for retry", page.Markup);
            Assert.DoesNotContain("retry attempts/", page.Markup);
        }, TimeSpan.FromSeconds(5));

        clock.Advance(TimeSpan.FromMinutes(1));
        File.WriteAllText(file, Publication(0));
        page.WaitForAssertion(() => Assert.Equal(["–", "Unavailable active", "–"],
            page.FindAll("section.stages .value").Select(value => value.TextContent.Trim())),
            TimeSpan.FromSeconds(5));
    }
}
