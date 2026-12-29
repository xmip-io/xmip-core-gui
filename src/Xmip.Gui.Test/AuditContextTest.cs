using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Xmip.Gui.Pages;
using Xmip.Gui.Surface;
using Xmip.Surface;

namespace Xmip.Gui.Test;

public sealed class AuditContextTest : BunitContext
{
    [Fact]
    public async Task ChangingClusterDiscardsThePreviousConnectionsLateAuditResult()
    {
        using TestFolder files = new("audit-context");
        TaskCompletionSource entered = new(TaskCreationOptions.RunContinuationsAsynchronously);
        using ManualResetEventSlim release = new();
        string fixture = Path.Combine(AppContext.BaseDirectory, "Fixture");
        string firstPath = files.Inside("first");
        string secondPath = files.Inside("second");
        Directory.CreateDirectory(firstPath);
        Directory.CreateDirectory(secondPath);
        using AskingSnapshot first = new(Path.Combine(fixture, "cluster.xmip"))
        {
            AuditSource = new ProgramAudit("test-first", firstPath),
            BeforeAudit = _ => { entered.TrySetResult(); release.Wait(); },
        };
        using AskingSnapshot second = new(Path.Combine(fixture, "cluster-cl2.xmip"))
        {
            AuditSource = new ProgramAudit("test-second", secondPath),
        };
        await File.WriteAllTextAsync(Path.Combine(firstPath, "audit.toml"),
            AuditViewTest.Record("01", "2026-09-29T10:00:01.000000000Z", "first",
                first.Root(), "start", "Begin", "Information", null),
            Xunit.TestContext.Current.CancellationToken);
        await File.WriteAllTextAsync(Path.Combine(secondPath, "audit.toml"),
            AuditViewTest.Record("02", "2026-09-29T10:00:02.000000000Z", "second",
                second.Root(), "start", "Begin", "Information", null),
            Xunit.TestContext.Current.CancellationToken);
        using ClusterSurfaces sources = ClusterSurfaces.Over([first, second]);
        Services.AddSingleton(sources);
        Services.AddSingleton(new ProgramAudit("test-browser", files.Path));
        Services.AddSingleton(_ => new RoleContext(Role.Operator, RoleAssignment.ProcessCaller()));
        NavigationManager nav = Services.GetRequiredService<NavigationManager>();
        string firstName = sources.Clusters[0];
        string secondName = sources.Clusters[1];
        nav.NavigateTo(ScopeLink.Audit(new(), new(firstName)));
        IRenderedComponent<Audit> page = Render<Audit>();
        try
        {
            await entered.Task.WaitAsync(TimeSpan.FromSeconds(5),
                Xunit.TestContext.Current.CancellationToken);
            nav.NavigateTo(ScopeLink.Audit(new(), new(secondName)));
            release.Set();
            page.WaitForAssertion(() =>
            {
                Assert.Empty(page.FindAll(".audit-opening"));
                string href = page.Find("a.audit-row").GetAttribute("href")!;
                Assert.Contains("record=02", href, StringComparison.Ordinal);
                Assert.DoesNotContain("record=01", page.Markup, StringComparison.Ordinal);
                Assert.Contains($"cluster={secondName}",
                    page.FindAll(".crumb-btn")[1].GetAttribute("href")!,
                    StringComparison.Ordinal);
            });
        }
        finally
        {
            release.Set();
            page.Dispose();
        }
    }

    /// <summary>The page reads its view again at each publication
    /// (<see cref="ClusterView"/>), several a second while Messages flow;
    /// the audit, and a verification of its chains, is asked again only
    /// where the question changed or the reader asks.</summary>
    [Fact]
    public void AVerificationIsAskedOnceHoweverOftenItsClusterPublishes()
    {
        using TestFolder files = new("audit-once");
        int asked = 0;
        string fixture = Path.Combine(AppContext.BaseDirectory, "Fixture", "cluster.xmip");
        using AskingSnapshot cluster = new(fixture)
        {
            AuditSource = new ProgramAudit("test-once", files.Path),
            BeforeAudit = _ => Interlocked.Increment(ref asked),
        };
        using ClusterSurfaces sources = ClusterSurfaces.Over(cluster);
        Services.AddSingleton(sources);
        Services.AddSingleton(new ProgramAudit("test-browser", files.Path));
        Services.AddSingleton(_ => new RoleContext(Role.Operator, RoleAssignment.ProcessCaller()));
        Services.GetRequiredService<NavigationManager>()
            .NavigateTo(ScopeLink.Audit(new() { Verify = true }));

        IRenderedComponent<Audit> page = Render<Audit>();
        page.WaitForAssertion(() => Assert.Empty(page.FindAll(".audit-opening")));
        for (int publication = 0; publication < 5; publication++)
        {
            page.Render();
        }

        Assert.Equal(1, asked);
        page.Find("button.audit-refresh").Click();
        page.WaitForAssertion(() => Assert.Equal(2, asked));
        page.WaitForAssertion(() => Assert.Empty(page.FindAll(".audit-opening")));
    }
}
