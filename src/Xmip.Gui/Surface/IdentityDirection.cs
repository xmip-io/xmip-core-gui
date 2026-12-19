using Xmip.Surface;

namespace Xmip.Gui.Surface;

/// <summary>The administration views' direction choices and browsing filters.</summary>
public static class IdentityDirection
{
    public const string Incoming = "receive";
    public const string Outgoing = "send";
    public const string Both = "both";

    public static IReadOnlyList<string> All { get; } = [Incoming, Outgoing, Both];

    public static string Name(string direction) => direction switch
    {
        Incoming => "Incoming identity",
        Outgoing => "Outgoing identity",
        Both => "Both",
        _ => "All directions",
    };

    public static string Of(IEnumerable<PartyIdentityRecord> identities)
    {
        ArgumentNullException.ThrowIfNull(identities);
        bool incoming = false;
        bool outgoing = false;
        foreach (PartyIdentityRecord identity in identities)
        {
            incoming |= identity.Purpose is Incoming or Both;
            outgoing |= identity.Purpose is Outgoing or Both;
        }
        return (incoming, outgoing) switch
        {
            (true, true) => Both,
            (true, false) => Incoming,
            (false, true) => Outgoing,
            _ => string.Empty,
        };
    }

    public static bool Matches(string filter, string direction)
    {
        ArgumentNullException.ThrowIfNull(filter);
        return filter.Length == 0 || direction == filter
            || (direction == Both && filter is Incoming or Outgoing);
    }
}
