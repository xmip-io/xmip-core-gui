using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Components;
using Xmip.Abi.Operate;
using Xmip.Gui.Surface;
using Xmip.Surface;

namespace Xmip.Gui.Pages;

// The Secrets page's code; the page itself is Secrets.razor.
public sealed partial class Secrets
{
    /// <summary>Where a secret is named, and where it is kept.</summary>
    public const string Named =
        "A Party's identity or a Location names the secret it presents with secret = \"<name>\"; "
        + "the node keeps "
        + "it sealed in its Administration Database and never shows its value.";

    /// <summary>What a caller without access is told instead of the listing.</summary>
    public const string ForOperators =
        "A current grant is required to list Secrets.";

    [SupplyParameterFromQuery(Name = "location")] public string? AskedLocation { get; set; }

    /// <summary>The stored kind selected in the Secrets submenu; null for all.</summary>
    [SupplyParameterFromQuery(Name = "kind")]
    public string? AskedKind { get; set; }

    private SecretSection? Selected => SecretSection.Named(AskedKind);

    private string SelectionName => Selected?.Name ?? "Secrets";

    private string ShownRefusal => Selected is null
        ? $"REFUSED: no secret kind is named '{AskedKind}'."
        : Refusal;

    private IReadOnlyList<SecretRecord> _kept = [];
    private IReadOnlyList<ArtifactEntry> _parties = [];
    private string _party = string.Empty;
    private string _direction = string.Empty;
    private IReadOnlyList<string> SecretNames => [.. _kept.Select(secret => secret.Name)];
    private Dictionary<string, string> Directions { get; set; } = [];

    private void SelectParty()
    {
        Directions = _parties
            .Where(party => _party.Length == 0 || party.Name == _party)
            .SelectMany(party => party.Identities)
            .Where(identity => !string.IsNullOrEmpty(identity.Secret))
            .GroupBy(identity => identity.Secret!, StringComparer.Ordinal)
            .ToDictionary(group => group.Key, IdentityDirection.Of,
                StringComparer.Ordinal);
        SelectKind();
    }

    private void DirectionChanged(ChangeEventArgs change)
    {
        _direction = change.Value?.ToString() ?? string.Empty;
        SelectKind();
    }

    private void IdentitiesChanged(IReadOnlyList<ArtifactEntry> parties)
    {
        _parties = parties;
        if (!_parties.Any(party => party.Name == _party))
        {
            _party = string.Empty;
        }
        SelectParty();
    }

    private IReadOnlyList<SecretRecord> Listed { get; set; } = [];

    private IReadOnlyList<string> Nodes { get; set; } = [];

    // What the listing was refused, and what the last act said, which stays
    // while the publications tick under it.
    private string Refusal { get; set; } = string.Empty;

    private string Answer { get; set; } = string.Empty;

    // The cluster and node last listed: a tick of the publication asks the
    // node nothing again; a move, or an act, does.
    private (string Cluster, string Node)? _listedAt;

    // The node the view stands at: the one the address names, or empty, the
    // one node the surface reaches.
    private string Node => AskedLocation ?? string.Empty;

    private string Counted => $"{English.Figure((ulong)Listed.Count)} secret(s)";

    private string Where => Node.Length == 0
        ? "a secret is set through the node this view reaches"
        : $"a secret is set through {Node}";

    protected override void Read()
    {
        if (Selected is null)
        {
            return;
        }

        (string Cluster, string Node) at = (Cluster, Node);

        if (at == _listedAt)
        {
            SelectKind();
            return;
        }

        if (_listedAt?.Cluster != Cluster)
        {
            _parties = [];
            _party = string.Empty;
            Directions.Clear();
        }
        _listedAt = at;
        List();
    }

    private void List()
    {
        Refusal = string.Empty;
        _kept = [];
        Listed = [];

        if (!Role.MayObserve())
        {
            return;
        }

        Nodes = Surface.NodeScopes();

        if (Surface.TrySecrets(
            Node, Role.Caller, out IReadOnlyList<SecretRecord>? secrets, out string? refusal))
        {
            _kept = secrets;
            SelectKind();
        }
        else
        {
            Refusal = Said(refusal);
        }
    }

    private void SelectKind()
    {
        Listed = Selected?.Kind is { } kind
            ? [.. _kept.Where(secret => string.Equals(secret.Kind, kind, StringComparison.Ordinal))]
            : _kept;
        Listed = [.. Listed.Where(secret =>
            (_party.Length == 0 || Directions.ContainsKey(secret.Name))
            && IdentityDirection.Matches(
                _direction, Directions.GetValueOrDefault(secret.Name, string.Empty)))];
    }

    // The node's words as they came, where they say what they are; else a
    // refusal.
    private static string Said(string words) =>
        words.StartsWith("REFUSED", StringComparison.Ordinal)
            || words.StartsWith("FAILED", StringComparison.Ordinal)
            ? words
            : $"REFUSED: {words}";

    // A set, through the one gate as the proven caller (ADR-0009, amendment
    // 2026-10-06), which refuses one whose role may not act; recorded in this
    // host's audit with what came of it (ADR-0062) as secret.set, with the
    // secret's name and kind — never its value — and said. The value is this
    // call's alone and is kept nowhere: it crosses as UTF-8 in a pinned array
    // of its own, overwritten once the node has answered. The string the form
    // bound it as is Blazor's, and goes with the call.
    private void Set((string Name, string Kind, string Value) asked)
    {
        string who = Role.Who ?? string.Empty;
        byte[] utf8 =
            GC.AllocateArray<byte>(Encoding.UTF8.GetByteCount(asked.Value), pinned: true);
        SecretOperation done;

        try
        {
            Encoding.UTF8.GetBytes(asked.Value, utf8);
            done = new GatedOperator(Surface, Role, Audited)
                .SetSecret(Node, asked.Name, asked.Kind, utf8, who, Role.Caller);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(utf8);
        }

        (AuditPhase phase, AuditSeverity severity) = ActSaid.Recorded(done.Outcome);
        Audited.Record(
            $"secret.{SecretOperation.Act}",
            phase,
            severity,
            done.Result,
            new Dictionary<string, string>
            {
                ["node"] = Node,
                ["secret"] = asked.Name,
                ["kind"] = asked.Kind,
                ["outcome"] = done.Outcome.Word(),
                ["who"] = who,
            });
        Answer = ActSaid.Answer(done.Outcome, done.Result);
        List();
    }
}
