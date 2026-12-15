using AngleSharp.Dom;
using Bunit;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Xmip.Gui.Pages;
using Xmip.Surface;

namespace Xmip.Gui.Test;

/// <summary>
/// A selected relationship on the Topology is its id, not the record read
/// when it was selected: a new publication shows what passes over it now in
/// the inspector, and the selection ends only when the link is gone. Its
/// mood carries what it means and its evidence as its tooltip.
/// </summary>
public sealed class TopologySelectionTest : BunitContext
{
    private const string Links = "[[topology.links]]";

    private readonly TestFolder _place = new("gui-topology");

    private readonly string _snapshot;

    public TopologySelectionTest()
    {
        _snapshot = _place.Inside("cluster.xmip");
        File.Copy(Path.Combine(AppContext.BaseDirectory, "Fixture", "cluster.xmip"), _snapshot);
        Services.AddSingleton(_ => ClusterSurfaces.Over(new SnapshotOperator(_snapshot)));
        Services.AddSingleton(_ => new RoleContext(Role.Observer, RoleAssignment.ProcessCaller()));
    }

    /// <inheritdoc />
    protected override async ValueTask DisposeAsyncCore()
    {
        await base.DisposeAsyncCore();
        _place.Dispose();
    }

    [Fact]
    public async Task ASelectedLinkIsReadAgainFromEachPublicationAndClearedOnlyWhenItIsGone()
    {
        IRenderedComponent<Topology> page = Render<Topology>();
        Assert.Equal("false", page.Find(".topology-details-toggle").GetAttribute("aria-expanded"));
        await page.FindAll("g.topology-link path.link-hit")[0]
            .KeyDownAsync(new KeyboardEventArgs { Key = "Enter" }).ConfigureAwait(true);
        Assert.Equal("true", page.Find(".topology-details-toggle").GetAttribute("aria-expanded"));
        string before = Said(page, "Evidence");
        Assert.DoesNotContain("now:", before, StringComparison.Ordinal);

        // Republished: every link's evidence says something new, ids kept.
        Publish(links => links.Replace(
            "\nevidence = \"", "\nevidence = \"now: ", StringComparison.Ordinal));

        // The view follows the publication; the inspector reads it as it lands.
        await page.WaitForAssertionAsync(() =>
            Assert.Equal($"now: {before}", Said(page, "Evidence"))).ConfigureAwait(true);

        // Republished without it: every link under another id.
        Publish(links => links.Replace("\nid = \"", "\nid = \"gone/", StringComparison.Ordinal));

        await page.WaitForAssertionAsync(() => Assert.DoesNotContain(
            page.FindAll(".topology-inspector dt"), dt => dt.TextContent == "Protocol"))
            .ConfigureAwait(true);
    }

    [Fact]
    public void ASelectedLinksMoodSaysWhatItMeansAndWhyAsItsTooltip()
    {
        IRenderedComponent<Topology> page = Render<Topology>();
        page.FindAll("g.topology-link path.link-hit")[0]
            .KeyDown(new KeyboardEventArgs { Key = "Enter" });

        IElement state = Beside(page, "State");
        string meaning = English.Meaning(English.MoodOf(state.TextContent));

        // What the mood means, the runtime's words, then the evidence.
        Assert.NotEmpty(meaning);
        Assert.Equal($"{meaning}\n{Said(page, "Evidence")}", state.GetAttribute("title"));
    }

    // The value the inspector gives beside the term <paramref name="term"/>.
    private static string Said(IRenderedComponent<Topology> page, string term)
    {
        return Beside(page, term).TextContent;
    }

    // The element the inspector gives beside the term <paramref name="term"/>.
    private static IElement Beside(IRenderedComponent<Topology> page, string term)
    {
        IElement dt = Assert.Single(
            page.FindAll(".topology-inspector dt"), dt => dt.TextContent == term);

        return dt.NextElementSibling!;
    }

    // Replace the publication whole, its links section changed by
    // <paramref name="change"/>, as a publisher replaces it.
    private void Publish(Func<string, string> change)
    {
        string text = File.ReadAllText(_snapshot);
        int links = text.IndexOf(Links, StringComparison.Ordinal);
        string next = text[..links] + change(text[links..]);
        File.WriteAllText(_snapshot + ".next", next);
        File.Move(_snapshot + ".next", _snapshot, overwrite: true);
    }
}
