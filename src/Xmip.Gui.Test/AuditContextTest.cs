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
}
