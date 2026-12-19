namespace Xmip.Gui.Surface;

/// <summary>A main-bar destination and its shared views. A host adds its own
/// administration tools separately, under their existing role gates.</summary>
public sealed record NavigationMenu(
    BarTab Tab, IReadOnlyList<BarTab> Entries, bool IsDirect = true)
{
    /// <summary>Related destinations reached through a submenu.</summary>
    public IReadOnlyList<NavigationMenu> Groups { get; init; } = [];

    /// <summary>Every destination in this menu and its submenus.</summary>
    public IEnumerable<BarTab> Destinations =>
        Entries.Concat(Groups.SelectMany(group => group.Destinations));

    /// <summary>The approved task order, shared by every host.</summary>
    public static IReadOnlyList<NavigationMenu> All { get; } =
    [
        Direct(new("monitor", "/monitor", "Monitor",
            Said: "Watch the cluster's health and what Receive, Work Process and Send carry",
            Visualizes: true)),
        Direct(new("dead-messages", "/dead-messages", "Dead Message Queue", "DMQ")),
        Direct(new("topology", "/topology", "Topology",
            Said: "Explore configured and observed communication between nodes and Parties",
            Visualizes: true)),
        Direct(new("instances", "/instances", "Instances",
            Said: "Inspect the instances held by Work Processes and their Journeys")),
        Direct(new("subscriptions", "/subscriptions", "Subscriptions",
            Said: "Inspect subscriptions, their state and the Messages they hold")),
        Direct(new("event-subscriptions", "/event-subscriptions", "Event subscriptions",
            Said: "See who subscribes to what Xmip did and the state of their deliveries")),
        Direct(new("reports", "/reports", "Reports",
            Said: "Browse operational and compliance reports, including Audit"),
            new BarTab("audit", ScopeLink.AuditPath, "Audit",
                Said: "Inspect and filter the activity recorded by Xmip programs")),
        new(new("administration", "/configuration", "Administration",
            Said: "Cluster configuration, secrets and certificate tools"),
        [
            new("configuration", "/configuration", "View configuration",
                Said: "Browse the published cluster tree and open a scope in the other views"),
            new("cluster-files", "/cluster-files", "Cluster configurations",
                Said: "Open cluster configurations read-only and edit their source in VS Code"),
            new("parties", "/parties", "Parties",
                Said: "Manage central incoming, outgoing and bidirectional identities"),
        ], IsDirect: false)
        {
            Groups =
            [
                new(new("secrets", "/secrets", "Secrets",
                    Said: "Manage passwords, keys, held certificates and other secrets"),
                [
                    .. SecretSection.All.Select(section => new BarTab(
                        section.Word, section.Href, section.Name, Said: section.Said)),
                    new("certificate", "/certificates", "Held certificates",
                        Said: "Certificates by type and role: operators, nodes, "
                            + "servers and authorities",
                        HostOnly: true),
                ], IsDirect: false),
            ],
        },
    ];

    private static NavigationMenu Direct(BarTab tab, params BarTab[] children) =>
        new(tab, [tab, .. children]);

    /// <summary>The main-bar entry a destination word belongs to.</summary>
    public static NavigationMenu? Named(ReadOnlySpan<char> word)
    {
        foreach (NavigationMenu menu in All)
        {
            if (word.SequenceEqual(menu.Tab.Word))
            {
                return menu;
            }

            foreach (BarTab entry in menu.Destinations)
            {
                if (word.SequenceEqual(entry.Word))
                {
                    return menu;
                }
            }
        }

        return null;
    }
}
