namespace Xmip.Gui.Test;

/// <summary>
/// Where Visualize Integration is Off or the reader asked for reduced motion, the
/// Topology still shows where traffic is (ADR-0052, amendment 2026-11-10):
/// the pulses stand along the line and a node that carried traffic keeps its
/// steady border. bUnit applies no stylesheet, so the rules are held here — each one
/// placed after and at least as specific as the rule it overrides, or the
/// browser keeps the motion — and so is the outline a pulse stands off its
/// line by. The Desktop and the Web load the one sheet, so both move, and
/// stand still, alike.
/// </summary>
public sealed class StillMotionStylesheetTest
{
    private const string Reduced = "@media (prefers-reduced-motion: reduce)";

    [Fact]
    public void StressColorsTheDotAndBarAndLeavesTheBorderNeutral()
    {
        Declared(null, ".topology-node .node-body", "stroke", "var(--muted)");
        Declared(null, ".topology-node .node-body", "stroke-dasharray", "none");
        Declared(null, ".topology-focus .focus-frame", "stroke", "var(--muted)");
        Declared(null, ".topology-node .node-load", "fill", "var(--mood)");
        Declared(null, ".topology-node .node-state", "fill", "var(--mood)");
        Assert.DoesNotContain(Stylesheet.Gui.For(".topology-node:is(.done, .fault) .node-body"),
            rule => rule.Says("stroke", "var(--mood)"));
    }

    [Fact]
    public void StillPulsesAreHiddenWhileVisualizedAndShownWhereOff()
    {
        int hidden = Declared(null, ".topology-link .pulses-still", "display", "none").At;
        int paused = Declared(
            null, ".topology-canvas.paused .topology-link .pulses-still", "display", "inline").At;
        int box = Declared(
            null, ".topology-canvas.paused .topology-node.active .node-body", "animation", "none")
            .At;

        Assert.True(hidden < paused, "shown paused after it is hidden");
        Assert.True(Declared(null, ".topology-node.active .node-body", "animation").At < box);
    }

    [Fact]
    public void ReducedMotionStopsEveryPulseAndKeepsWhereTrafficIs()
    {
        CssRule[] block = [.. Stylesheet.Gui.Rules.Where(rule => rule.Within == Reduced)];
        Assert.True(block.Length > 0, "the sheet answers a reader who asked for reduced motion");

        Declared(Reduced, ".topology-link .pulses-moving", "display", "none");
        Declared(Reduced, ".topology-link .pulses-still", "display", "inline");
        // As specific as the rule that animates a busy node's box, so it
        // wins by coming later: `.topology-node .node-body` would lose.
        CssRule box = Declared(Reduced, ".topology-node.active .node-body", "animation", "none");
        Assert.True(box.Declares("stroke-opacity"), "the border stays visible without motion");
        int at = block.Min(rule => rule.At);
        Assert.True(
            Declared(null, ".topology-link .pulses-still", "display", "none").At < at
                && Declared(null, ".topology-node.active .node-body", "animation").At < at,
            "the block comes after the rules it overrides");
    }

    [Fact]
    public void APulseIsOutlinedInThePaperSoItStandsOffTheLineItRides()
    {
        // The review of the first plan: a pulse of the line's own color,
        // outlined in the paper at 2.5, so it shows on a streaming line five
        // wide (its radius is Motion.Radius, held by MotionTest).
        CssRule pulse = Declared(null, ".topology-link .flow-particle", "stroke", "var(--paper)");
        Assert.True(pulse.Says("stroke-width", "2.5"));
    }

    [Fact]
    public void TheDesktopAndTheWebLoadTheOneStylesheet()
    {
        string hosts = Path.Combine(Module(), "src");
        string desktop = File.ReadAllText(
            Path.Combine(hosts, "Xmip.Operations", "wwwroot", "index.html"));
        string web = File.ReadAllText(
            Path.Combine(hosts, "Xmip.Gui.Web", "Components", "App.razor"));

        Assert.Contains("\"_content/Xmip.Gui/xmip.css\"", desktop, StringComparison.Ordinal);
        Assert.Contains("\"_content/Xmip.Gui/xmip.css\"", web, StringComparison.Ordinal);
    }

    // The first rule for `selector` declaring `property`, as `value` where
    // one is given: anywhere in the sheet where `within` is null, else in
    // that at-rule alone. Fails where there is none.
    private static CssRule Declared(
        string? within, string selector, string property, string? value = null)
    {
        CssRule? found = Stylesheet.Gui.For(selector).FirstOrDefault(rule =>
            (within is null || rule.Within == within)
            && (value is null ? rule.Declares(property) : rule.Says(property, value)));
        Assert.True(found is not null, $"no rule {selector} {{ {property}: {value} }}");

        return found;
    }

    // The GUI module's root, above this test's build.
    private static string Module()
    {
        for (DirectoryInfo? at = new(AppContext.BaseDirectory); at is not null; at = at.Parent)
        {
            if (File.Exists(Path.Combine(at.FullName, "src", "Xmip.Gui", "Xmip.Gui.csproj")))
            {
                return at.FullName;
            }
        }

        throw new DirectoryNotFoundException(
            $"{AppContext.BaseDirectory} is not inside the GUI module");
    }
}
