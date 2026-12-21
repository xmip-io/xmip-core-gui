using Xmip.Gui.Surface;

namespace Xmip.Gui.Test;

/// <summary>
/// The one rule for the bar's order, wherever it is kept (ADR-0052,
/// amendment 2026-11-12): a word it does not know is dropped, a view named
/// twice counts once, a view it does not name follows in the default order;
/// the Web host keeps an order only for a path on itself; the Desktop's
/// file keeps what else it holds. Each of the operator's choices — the
/// theme, the accent color and Visualize Integration — is read by one rule too
/// (<see cref="Choices"/>; ADR-0052, amendment 2026-12-08).
/// </summary>
public sealed class BarOrderTest : IDisposable
{
    private readonly TestFolder _folder = new("bar-order");

    public void Dispose()
    {
        _folder.Dispose();
    }

    [Fact]
    public void AnOrderIsReadByOneRuleAndNothingIsLost()
    {
        Assert.Equal(BarOrder.Default, BarOrder.Read(null));
        Assert.Equal(BarOrder.Default, BarOrder.Read("unknown, ,"));

        IReadOnlyList<BarTab> read = BarOrder.Read("reports, nonsense,topology,reports");

        // A kept order is read by the same rule whatever the default: the
        // views it names, then the rest in the default's order.
        Assert.Equal(
            [
                "reports", "topology", "monitor", "instances", "dead-messages",
                "subscriptions", "event-subscriptions", "administration",
            ], read.Select(Word));
        Assert.Equal(BarOrder.Default.Count, read.Count);
        Assert.Equal(read, BarOrder.Read(BarOrder.Say(read)));
        Assert.Equal("/reports", BarOrder.Start(read));
        Assert.Equal("/topology", BarOrder.Start(BarOrder.Default));

        // Reports and administration destinations name their containing entry.
        IReadOnlyList<BarTab> older = BarOrder.Read(
            "secrets,audit,configuration,reports,monitor,topology,instances,subscriptions,"
            + "event-subscriptions,dead-messages");
        Assert.Equal(
            [
                "administration", "reports", "monitor", "topology", "instances",
                "subscriptions", "event-subscriptions", "dead-messages",
            ],
            older.Select(Word));
        Assert.Equal("/configuration", BarOrder.Start(older));
    }

    [Fact]
    public void AViewMovesWithinTheBarAndNoFurther()
    {
        IReadOnlyList<BarTab> order = BarOrder.Default;

        Assert.Equal("reports", Word(BarOrder.Moved(order, "reports", 0)[0]));
        Assert.Equal("monitor", Word(BarOrder.Moved(order, "monitor", 99)[^1]));
        Assert.Equal("monitor", Word(BarOrder.Moved(order, "monitor", -3)[0]));
        Assert.Same(order, BarOrder.Moved(order, "nowhere", 1));
    }

    [Fact]
    public void TheWebHostKeepsAChoiceAndSendsBackOnlyToAPathOnItself()
    {
        // Every view is kept, the ones the order named first; the default
        // and each choice's default delete their cookies.
        Assert.Equal(
            BarOrder.Say(BarOrder.Read("reports,monitor")), BarOrder.Kept("reports,monitor"));
        Assert.Null(BarOrder.Kept("topology,monitor,instances"));
        Assert.NotNull(BarOrder.Kept("monitor,topology,instances"));
        Assert.NotNull(BarOrder.Kept("monitor,dead-messages,topology"));
        Assert.Null(BarOrder.Kept(BarOrder.Say(BarOrder.Default)));
        Assert.Null(BarOrder.Kept(string.Empty));
        Assert.Equal("dark", Choices.Theme.Kept("dark"));
        Assert.Null(Choices.Theme.Kept("system"));
        Assert.Null(Choices.Theme.Kept("purple"));
        Assert.Equal("off", Choices.VisualizeIntegration.Kept("off"));
        Assert.Null(Choices.VisualizeIntegration.Kept("on"));
        Assert.Equal("teal", Choices.Accent.Kept(" teal "));
        Assert.Equal("monochrome", Choices.Accent.Kept("monochrome"));
        Assert.Null(Choices.Accent.Kept("green"));
        Assert.Null(Choices.Accent.Kept("#ff0000"));
        Assert.Equal(
            ["xmip-theme", "xmip-accent", "xmip-visualize-integration"],
            Choices.All.Select(choice => choice.Cookie));

        string topology = $"/topology?cluster={TestCluster.Read().Name}";
        Assert.Equal(topology, PreferenceCookie.Back(topology));
        string?[] elsewhere = ["https://elsewhere.example", "//elsewhere", "/\\x", "", null];

        foreach (string? back in elsewhere)
        {
            Assert.Equal("/", PreferenceCookie.Back(back));
        }
    }

    [Fact]
    public void EachChoiceIsReadByOneRuleAndOffersEveryValueOnceWithATooltip()
    {
        Choice<Theme> theme = Choices.Theme;
        Assert.Equal(
            [Theme.System, Theme.Light, Theme.Dark, Theme.System],
            [theme.Read(null), theme.Read("light"), theme.Read(" dark "), theme.Read("unknown")]);
        Assert.All(
            Enum.GetValues<Theme>(), each => Assert.Equal(each, theme.Read(theme.Word(each))));
        Assert.All(Enum.GetValues<VisualizeIntegration>(), each =>
            Assert.Equal(
                each,
                Choices.VisualizeIntegration.Read(Choices.VisualizeIntegration.Word(each))));
        Assert.All(Enum.GetValues<Accent>(), each =>
            Assert.Equal(each, Choices.Accent.Read(Choices.Accent.Word(each))));
        Assert.Equal(VisualizeIntegration.On, Choices.VisualizeIntegration.Default);
        Assert.Equal(Accent.Green, Choices.Accent.Default);

        // Each offers every value of its own once, and says what it does.
        Assert.Equal(Enum.GetValues<Theme>().Length, theme.Offers.Count);
        Assert.Equal(
            Enum.GetValues<VisualizeIntegration>().Length,
            Choices.VisualizeIntegration.Offers.Count);
        Assert.Equal(Enum.GetValues<Accent>().Length, Choices.Accent.Offers.Count);
        Assert.All(Choices.All, choice =>
        {
            Assert.False(string.IsNullOrWhiteSpace(choice.Said), "the row's tooltip");
            Assert.Equal(
                choice.Offers.Count,
                choice.Offers.Select(offer => offer.Word).Distinct().Count());
            Assert.All(
                choice.Offers, offer => Assert.False(string.IsNullOrWhiteSpace(offer.Said)));
        });
    }

    [Fact]
    public void TheDesktopsFileKeepsAnOrderAndEachChoiceBesideWhatElseItHolds()
    {
        string path = _folder.Inside(PreferenceFile.Name);
        File.WriteAllText(path, "# the operator's own\n[other]\nkept = \"yes\"\n");

        new PreferenceFile(path).Keep(BarOrder.Moved(BarOrder.Default, "reports", 0));

        Assert.Equal("reports", Word(new PreferenceFile(path).Order[0]));
        string written = File.ReadAllText(path);
        Assert.Contains("kept = \"yes\"", written, StringComparison.Ordinal);
        Assert.Contains("# the operator's own", written, StringComparison.Ordinal);

        new PreferenceFile(path).Keep(Choices.Theme, Theme.Dark);
        new PreferenceFile(path).Keep(Choices.Accent, Accent.Violet);
        new PreferenceFile(path).Keep(Choices.VisualizeIntegration, VisualizeIntegration.Off);
        Assert.Equal(Theme.Dark, new PreferenceFile(path).Chosen(Choices.Theme));
        Assert.Equal(Accent.Violet, new PreferenceFile(path).Chosen(Choices.Accent));
        Assert.Equal(
            VisualizeIntegration.Off,
            new PreferenceFile(path).Chosen(Choices.VisualizeIntegration));
        Assert.Equal("reports", Word(new PreferenceFile(path).Order[0]));
        Assert.Contains(
            "[visualize-integration]", File.ReadAllText(path), StringComparison.Ordinal);

        new PreferenceFile(path).Keep(null);
        new PreferenceFile(path).Keep(Choices.Theme, Theme.System);
        new PreferenceFile(path).Keep(Choices.VisualizeIntegration, VisualizeIntegration.On);
        Assert.Equal(BarOrder.Default, new PreferenceFile(path).Order);
        Assert.Equal(Theme.System, new PreferenceFile(path).Chosen(Choices.Theme));
        Assert.Equal(
            VisualizeIntegration.On,
            new PreferenceFile(path).Chosen(Choices.VisualizeIntegration));
        Assert.Equal(Accent.Violet, new PreferenceFile(path).Chosen(Choices.Accent));

        File.WriteAllText(path, "this is [not toml");
        Assert.Equal(BarOrder.Default, new PreferenceFile(path).Order);
        Assert.Equal(Theme.System, new PreferenceFile(path).Chosen(Choices.Theme));
        Assert.Equal(Accent.Green, new PreferenceFile(path).Chosen(Choices.Accent));
    }

    private static string Word(BarTab tab)
    {
        return tab.Word;
    }
}
