using AngleSharp.Dom;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Xmip.Operations.Components.Pages;

namespace Xmip.Operations.Test;

/// <summary>
/// The Configure page as an operator meets it, rendered over the runtime this
/// estate built: edits not saved are never lost by leaving — the page holds
/// the way out and asks save, discard or stay — Discard changes drops them,
/// a save over another editor's change is refused and offers a reload, the
/// node configured here is planned and never said to start, and every
/// control is named for what it edits.
/// </summary>
public sealed class ConfigurePageTest : BunitContext
{
    private const string Elsewhere = "http://localhost/elsewhere";

    private readonly TestFolder _directory = new("configure-page");

    private readonly string _path;

    public ConfigurePageTest()
    {
        _path = Estate.Written(_directory.Path).Path;
        Services.AddSingleton(_ => new RuntimeCommands(
            Estate.Library(),
            new ProgramAudit("xmip-operations", _directory.Inside("audit")),
            new SliceDelivery(
                _path, _directory.Inside("slices"), Estate.Cluster.Nodes[0],
                _directory.Inside("kept"))));
        Services.AddSingleton(_ => new RoleContext(Role.Operator, RoleAssignment.ProcessCaller()));
    }

    // The test's own token, cancelled when the run is.
    private static CancellationToken Stop => Xunit.TestContext.Current.CancellationToken;

    private NavigationManager Nav => Services.GetRequiredService<NavigationManager>();

    [Fact]
    public async Task LeavingWithEditsNotSavedIsHeldAndStayKeepsThem()
    {
        IRenderedComponent<Configure> page = Edited();

        await Leave(page);

        Assert.NotEqual(Elsewhere, Nav.Uri);
        IElement asked = page.Find(".leaving");
        Assert.Contains("not saved", asked.TextContent, StringComparison.Ordinal);

        await page.Find(".leaving button.stay").ClickAsync(new MouseEventArgs());

        Assert.Empty(page.FindAll(".leaving"));
        Assert.NotEmpty(page.FindAll(".changed"));
        Assert.NotEqual(Elsewhere, Nav.Uri);
    }

    [Fact]
    public async Task DiscardAndLeaveDropsTheEditsAndGoes()
    {
        string before = await File.ReadAllTextAsync(_path, Stop);
        IRenderedComponent<Configure> page = Edited();

        await Leave(page);
        await page.Find(".leaving button.discard").ClickAsync(new MouseEventArgs());

        Assert.Equal(Elsewhere, Nav.Uri);
        Assert.Equal(
            before, await File.ReadAllTextAsync(_path, Stop));
    }

    [Fact]
    public async Task SaveAndLeaveWritesTheEditsAndGoes()
    {
        IRenderedComponent<Configure> page = Edited();

        await Leave(page);
        await page.Find(".leaving button.primary").ClickAsync(new MouseEventArgs());

        Assert.Equal(Elsewhere, Nav.Uri);
        Assert.Contains(
            "edited-here",
            await File.ReadAllTextAsync(_path, Stop),
            StringComparison.Ordinal);
    }

    [Fact]
    public async Task LeavingWithNothingChangedIsNotHeld()
    {
        IRenderedComponent<Configure> page = Render<Configure>();

        await Leave(page);

        Assert.Equal(Elsewhere, Nav.Uri);
        Assert.Empty(page.FindAll(".leaving"));
    }

    [Fact]
    public void DiscardChangesIsOfferedOnlyWhileThereAreEditsAndDropsThem()
    {
        IRenderedComponent<Configure> page = Render<Configure>();
        Assert.True(page.Find(".path button.discard").HasAttribute("disabled"));

        page = Edited();
        IElement discard = page.Find(".path button.discard");
        Assert.False(discard.HasAttribute("disabled"));

        discard.Click();

        Assert.Empty(page.FindAll(".changed"));
        Assert.DoesNotContain(
            "edited-here", page.Find("input[aria-label='name value']").GetAttribute("value"),
            StringComparison.Ordinal);
    }

    [Fact]
    public void ASaveOverAnotherEditorsChangeIsRefusedAndOffersAReload()
    {
        IRenderedComponent<Configure> page = Edited();
        File.AppendAllText(_path, "# saved by another editor\n");

        page.Find(".path button.primary").Click();

        Assert.Contains(
            "changed on disk", page.Find(".status").TextContent, StringComparison.Ordinal);
        Assert.Contains("another editor", File.ReadAllText(_path), StringComparison.Ordinal);
        Assert.DoesNotContain("edited-here", File.ReadAllText(_path), StringComparison.Ordinal);

        page.Find(".path button.reload").Click();

        Assert.Empty(page.FindAll(".changed"));
        Assert.Empty(page.FindAll(".path button.reload"));
    }

    [Fact]
    public void TheNodeConfiguredHereIsPlannedNeverSaidToStart()
    {
        IRenderedComponent<Configure> page = Render<Configure>();
        string node = Estate.Cluster.Nodes[0];

        Assert.Equal($"Plan {node}", page.Find(".path button.plan").TextContent.Trim());
        Assert.Equal("configured here", page.Find(".configs .badge").TextContent.Trim());
        Assert.DoesNotContain("Start", page.Find(".path").TextContent, StringComparison.Ordinal);
        Assert.DoesNotContain("started", page.Markup, StringComparison.Ordinal);

        page.Find(".path button.plan").Click();

        Assert.DoesNotContain(
            "started", page.Find(".status").TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public void EveryControlIsNamedForWhatItEdits()
    {
        IRenderedComponent<Configure> page = Render<Configure>();
        page.Find(".configs .config-item").Click();

        IReadOnlyList<IElement> controls = page.FindAll(".cfg input, .cfg select, .cfg textarea");
        Assert.NotEmpty(controls);
        Assert.All(controls, control => Assert.False(
            string.IsNullOrWhiteSpace(control.GetAttribute("aria-label")), control.OuterHtml));

        // A value's control says whose value it is; a remove says what it removes.
        Assert.NotEmpty(page.FindAll("input[aria-label='name value']"));
        IReadOnlyList<IElement> removes = page.FindAll("button.del");
        Assert.NotEmpty(removes);
        Assert.All(removes, remove => Assert.StartsWith(
            "Remove ",
            remove.GetAttribute("aria-label") ?? string.Empty,
            StringComparison.Ordinal));
    }

    /// <summary>
    /// Every key carries what it means as its tooltip, written or offered, in
    /// the runtime's words: a Send Port's large Message switch written, the
    /// large lane's threads written in the cluster's [tuning], and its chunks
    /// offered there, said beneath the key too once it is named (ADR-0018,
    /// amendment 2026-12-03).
    /// </summary>
    [Fact]
    public void EveryKeyCarriesWhatItMeansWrittenOrOffered()
    {
        ClusterConfiguration cluster = Estate.Large(_directory.Path);
        ArtifactView? shared = cluster.Views.Of("cluster");
        Assert.NotNull(shared);
        ArtifactEntry tuning = shared.Entries.Single(entry => entry.Name == "tuning");
        string chunks = tuning.Offered.Single(key => key.Key == "large_chunks_per_thread").Meaning;
        Assert.NotEmpty(chunks);

        IRenderedComponent<Configure> page = Render<Configure>();
        page.FindAll(".configs .config-item")
            .Single(item => item.QuerySelector(".config-name")?.TextContent == "Send Port")
            .Click();
        // Opened from the list, the entry's editor is drawn at once: the page
        // holds the entry open, so the list's open renders the page again.
        page.Find($"button[aria-label^='Open {Estate.LargeSendPort}']").Click();
        Assert.Contains(
            "large Messages",
            Key(Writing(page, "allow_large_message"), "allow_large_message").GetAttribute("title"),
            StringComparison.Ordinal);

        page.Find(".configs .config-item").Click();
        Assert.Contains(
            "large lane",
            Key(Writing(page, "large_threads"), "large_threads").GetAttribute("title"),
            StringComparison.Ordinal);
        NewKey(page).Input("large_chunks_per_thread");

        Assert.Equal(chunks, page.Find(".cfg p.meaning").TextContent);
        Assert.Equal(chunks, NewKey(page).GetAttribute("title"));
    }

    // The key being added to the cluster's [tuning], as drawn now.
    private static IElement NewKey(IRenderedComponent<Configure> page)
    {
        IElement? adding =
            Writing(page, "large_threads").QuerySelector("input[aria-label='New key']");
        Assert.NotNull(adding);
        return adding;
    }

    // The editor of the entry that writes `key`.
    private static IElement Writing(IRenderedComponent<Configure> page, string key)
    {
        return page.FindAll(".cfg .group").Single(group => group.QuerySelectorAll("code")
            .Any(code => code.TextContent == key));
    }

    // A written key of an entry's editor.
    private static IElement Key(IElement editor, string key)
    {
        return editor.QuerySelectorAll("code").Single(code => code.TextContent == key);
    }

    // The page with the cluster's name edited and not saved.
    private IRenderedComponent<Configure> Edited()
    {
        IRenderedComponent<Configure> page = Render<Configure>();
        page.Find("input[aria-label='name value']").Change("\"edited-here\"");
        Assert.NotEmpty(page.FindAll(".changed"));
        return page;
    }

    private Task Leave(IRenderedComponent<Configure> page)
    {
        return page.InvokeAsync(() => Nav.NavigateTo(Elsewhere));
    }

    /// <inheritdoc />
    protected override async ValueTask DisposeAsyncCore()
    {
        await base.DisposeAsyncCore();
        _directory.Dispose();
    }
}
