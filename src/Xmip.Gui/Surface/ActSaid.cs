using Xmip.Abi.Operate;
using Xmip.Operate;
using Xmip.Surface;

namespace Xmip.Gui.Surface;

/// <summary>
/// What a view that acts on what a node publishes says of an act, written
/// once for every kind — the Subscriptions (ADR-0013, amendment 2026-09-30),
/// the Event subscriptions (ADR-0065, amendment 2026-09-29) and the Dead
/// Message Queue (ADR-0052, amendment 2026-10-01): where an act goes and what
/// came of it.
/// </summary>
public static class ActSaid
{
    /// <summary>
    /// Where an act goes, said once: nowhere, and why in the surface's own
    /// words, where it declines every act — a snapshot is never acted on —
    /// read from what the surface says it takes, never from its kind
    /// (<see cref="IOperatorSurface.Declines"/>; ADR-0052, amendment
    /// 2026-12-09); else asked at a node's door, and
    /// <paramref name="holder"/> takes it (ADR-0014, amendment 2026-11-13).
    /// </summary>
    public static string Where(IOperatorSurface surface, string holder)
    {
        ArgumentNullException.ThrowIfNull(surface);

        return surface.Declines is { Length: > 0 } declines
            ? $"no act is taken here: {declines}"
            : $"an act is asked at a node's door and taken by {holder}";
    }

    /// <summary>What came of an act, as the view says it: what was applied
    /// as the surface said it, and anything else as a refusal.</summary>
    public static string Answer(bool applied, string result)
    {
        return Answer(applied ? Acted.Taken : Acted.Refused, result);
    }

    /// <summary>What came of an act at a node's door, as the view says it:
    /// taken, and asked — <c>asked of</c> the node, <c>not taken yet</c> — as the node
    /// said them (ADR-0014, amendment 2026-11-13), and anything else as a
    /// refusal.</summary>
    public static string Answer(Acted outcome, string result)
    {
        ArgumentNullException.ThrowIfNull(result);

        return outcome != Acted.Refused
            || result.StartsWith("REFUSED", StringComparison.Ordinal)
                ? result
                : $"REFUSED: {result}";
    }

    /// <summary>The audit phase and severity a view records an act that came
    /// to <paramref name="outcome"/> with: asked is no failure.</summary>
    public static (AuditPhase Phase, AuditSeverity Severity) Recorded(Acted outcome)
    {
        return outcome == Acted.Refused
            ? (AuditPhase.Failure, AuditSeverity.Warning)
            : (AuditPhase.Execute, AuditSeverity.Information);
    }

    /// <summary>
    /// Why every action is grayed for the person at the keyboard where they
    /// may not act: no caller proven, or a role that only watches. Every role
    /// sees every action; only a role that may operate takes one (ADR-0009;
    /// ADR-0052, amendment 2026-12-09), and the one gate refuses it again
    /// whatever a screen offers (<see cref="GatedOperator"/>).
    /// </summary>
    public static string MayNot(RoleContext role)
    {
        ArgumentNullException.ThrowIfNull(role);

        return role.Caller is null
            ? "REFUSED: no caller was proven here, so nothing is acted on"
            : $"REFUSED: {role.Who} is {role.Role}, who {role.Role.Describe()}; "
                + "only an Operator acts";
    }

    /// <summary>
    /// Why an act is grayed before anything is asked, or empty where it is
    /// offered: the surface's own words where it declines every act — a
    /// snapshot is never acted on (<see cref="IOperatorSurface.Declines"/>) —
    /// else the gate's refusal where the person at the keyboard may not act
    /// (<see cref="MayNot"/>). One rule for the action bar and the Monitor's
    /// Pause and Resume, so every role sees every act, grayed with why
    /// (ADR-0052, amendment 2026-12-09).
    /// </summary>
    public static string Grayed(IOperatorSurface surface, RoleContext role)
    {
        ArgumentNullException.ThrowIfNull(surface);
        ArgumentNullException.ThrowIfNull(role);

        return surface.Declines is { Length: > 0 } declines
            ? declines
            : role.MayOperate() ? string.Empty : MayNot(role);
    }

    /// <summary>
    /// What came of an action on one object, recorded in this host's audit
    /// (ADR-0062) as <c>&lt;type&gt;.&lt;action&gt;</c> — the type's word and
    /// the action's, the runtime's — with the node, the object by its type's
    /// word, who asked and the outcome: one record per object, taken, asked
    /// or refused.
    /// </summary>
    public static void Record(
        ProgramAudit audit, (ObjectType Type, ActionDeclared Action) declared,
        ObjectActed done, string who)
    {
        ArgumentNullException.ThrowIfNull(audit);
        ArgumentNullException.ThrowIfNull(done);

        (ObjectType type, ActionDeclared action) = declared;
        (AuditPhase phase, AuditSeverity severity) = Recorded(done.Outcome);

        audit.Record(
            $"{type.Audited}.{action.Word}",
            phase,
            severity,
            done.Said,
            new Dictionary<string, string>
            {
                ["node"] = done.Node,
                [type.Word] = done.Target,
                ["action"] = action.Name,
                ["outcome"] = done.Outcome.Word(),
                ["who"] = who,
            });
    }
}
