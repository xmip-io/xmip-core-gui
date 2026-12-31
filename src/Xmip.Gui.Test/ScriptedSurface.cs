using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using System.Text;
using Xmip.Abi.Operate;
using Xmip.Operate;
using Xmip.Surface;

namespace Xmip.Gui.Test;

/// <summary>
/// A surface a test composes (ADR-0068, clause 5): the failed Messages it
/// answers are the test's, page by page, or none at all where
/// <see cref="Listing"/> is null — a surface that cannot list them. Every
/// act and every watch begun is counted; a watch says its first view and
/// ends, as a surface that gave up does.
/// </summary>
internal sealed class ScriptedSurface : IOperatorSurface
{
    /// <summary>What a question for the failed Messages at a scope, from a
    /// place, is answered; null where this surface cannot list them.</summary>
    public Func<string, ulong, XmipFailedMessageList>? Listing { get; set; }

    /// <summary>Every place the failed Messages were asked from, in order.</summary>
    public List<ulong> Asked { get; } = [];

    /// <summary>Every object an action was taken on, as <c>action
    /// target</c>.</summary>
    public List<string> Acts { get; } = [];

    /// <summary>How many watches were begun.</summary>
    public int Watches { get; private set; }

    /// <summary>Whether a watch, past its first notice, stays open until its
    /// token is cancelled rather than ending on its own.</summary>
    public bool Holds { get; set; }

    /// <summary>How many watches ended, their enumeration finished.</summary>
    public int Ended { get; private set; }

    /// <summary>The secrets the node keeps; null where this surface reaches
    /// no node, and so lists none.</summary>
    public List<SecretRecord>? Kept { get; set; }

    /// <summary>Every node the secrets were listed at, in order.</summary>
    public List<string> Listings { get; } = [];

    /// <summary>Every secret set, as <c>node name kind value who</c>: what
    /// reached the surface, so a test sees the value crossed and nothing
    /// else held it.</summary>
    public List<string> SecretsSet { get; } = [];

    /// <summary>The publication it answers as TOML; empty for none.</summary>
    public string Publication { get; init; } = string.Empty;

    /// <summary>How many times its publication was asked for.</summary>
    public int PublicationsAsked { get; private set; }

    /// <inheritdoc />
    public string Source => "scripted";

    /// <inheritdoc />
    public bool IsAvailable { get; set; } = true;

    /// <inheritdoc />
    /// <remarks>Empty: this surface takes every act, as a node's door
    /// would.</remarks>
    public string Declines => string.Empty;

    /// <inheritdoc />
    public string Published()
    {
        PublicationsAsked++;

        return Publication;
    }

    public IReadOnlyList<HealthRecord> Conditions { get; set; } = [];

    /// <inheritdoc />
    public IReadOnlyList<HealthRecord> Health(string scope)
    {
        return Conditions;
    }

    /// <inheritdoc />
    public MeasurementRecord? Measure(string scope, Counted counted)
    {
        return null;
    }

    /// <inheritdoc />
    public XmipFailedMessageList FailedMessages(string scope, ulong from = 0, uint most = 0)
    {
        Asked.Add(from);

        return Listing is { } listing ? listing(scope, from) : XmipFailedMessageList.Unlisted;
    }

    /// <inheritdoc />
    /// <remarks>Each object taken, recorded as <c>action target</c> in the
    /// action's word; the preview is the runtime's, the interface's
    /// own.</remarks>
    public IReadOnlyList<ObjectActed> Act(
        uint action, IReadOnlyList<IActionable> objects, string who, HeldCaller? caller)
    {
        (ObjectType Type, ActionDeclared Action) declared =
            RuntimeLibrary.Rules.Actions.Declared(action)
            ?? throw new ArgumentOutOfRangeException(nameof(action), action, "not declared");

        return
        [
            .. objects.Select(one =>
            {
                Acts.Add($"{declared.Action.Word} {one.Target}");

                return new ObjectActed(
                    one.Node, one.Target, declared.Type.Name, declared.Action.Name,
                    Acted.Taken, "applied");
            }),
        ];
    }

    /// <inheritdoc />
    public bool TrySecrets(
        string node,
        HeldCaller? caller,
        [NotNullWhen(true)] out IReadOnlyList<SecretRecord>? secrets,
        [NotNullWhen(false)] out string? refusal)
    {
        Listings.Add(node);
        secrets = Kept is { } kept ? [.. kept] : null;
        refusal = secrets is null ? $"{Source} reaches no node, so lists no secrets" : null;

        return secrets is not null;
    }

    /// <inheritdoc />
    public SecretOperation SetSecret(
        string node,
        string name,
        string kind,
        ReadOnlySpan<byte> utf8,
        string who,
        HeldCaller? caller)
    {
        SecretsSet.Add($"{node} {name} {kind} {Encoding.UTF8.GetString(utf8)} {who}");

        if (Kept is not { } kept)
        {
            return SecretOperation.Declined(node, name, "REFUSED: reaches no node");
        }

        kept.RemoveAll(secret => secret.Name == name);
        kept.Add(new SecretRecord(name, kind, DateTimeOffset.UtcNow, who));

        return new SecretOperation(node, name, true, $"the secret '{name}', a {kind}, is set");
    }

    /// <inheritdoc />
    public async IAsyncEnumerable<SurfaceChange> WatchAsync(
        [EnumeratorCancellation] CancellationToken stop = default)
    {
        Watches++;

        try
        {
            yield return SurfaceChange.Initial(Source);

            if (Holds)
            {
                await Task.Delay(Timeout.InfiniteTimeSpan, stop)
                    .ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
            }
        }
        finally
        {
            Ended++;
        }
    }

    /// <inheritdoc />
    public string PauseScope(string scope, string who, HeldCaller? caller)
    {
        return string.Empty;
    }

    /// <inheritdoc />
    public string ResumeScope(string scope, HeldCaller? caller)
    {
        return string.Empty;
    }
}
