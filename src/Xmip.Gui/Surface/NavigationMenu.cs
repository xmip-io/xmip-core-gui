namespace Xmip.Gui.Surface;

/// <summary>A main-bar destination and its shared views. A host adds its own
/// administration tools separately, under their existing role gates.</summary>
public sealed record NavigationMenu(
    BarTab Tab, IReadOnlyList<BarTab> Entries, bool IsDirect = true)
{
    /// <summary>The approved task order, shared by every host.</summary>
    public static IReadOnlyList<NavigationMenu> All { get; } =
    [
        Direct(new("monitor", "/monitor", "Monitor",
            Said: "Watch the cluster's health and what Receive, Work Process and Send carry")),
        Direct(new("dead-messages", "/dead-messages", "Dead Message Queue", "DMQ")),
        Direct(new("topology", "/topology", "Topology",
            Said: "Explore configured and observed communication between nodes and Parties")),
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
            new("configure", "/configure", "Edit cluster",
                Said: "Edit cluster.xmip, its nodes and artifacts", HostOnly: true),
            new("secrets", "/secrets", "Secrets",
                Said: "Manage named secrets kept by nodes; stored values are never shown"),
            new("certificate", "/certificate", "My certificate",
                Said: "Your own certificate, with its key kept on this device", HostOnly: true),
            new("authority", "/authority", "Certificate authority",
                Said: "The cluster's certificate authority, kept on this machine", HostOnly: true),
        ], IsDirect: false),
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

            foreach (BarTab entry in menu.Entries)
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
