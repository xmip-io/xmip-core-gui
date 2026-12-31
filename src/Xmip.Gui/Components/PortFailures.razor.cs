using Microsoft.AspNetCore.Components;
using Xmip.Gui.Surface;
using Xmip.Operate;
using Xmip.Surface;

namespace Xmip.Gui.Components;

// The PortFailures component's code; the component itself is PortFailures.razor.
public sealed partial class PortFailures
{
    /// <summary>What a blocked key is, in the words the view says it.</summary>
    public const string BlockedSaid =
        "BLOCKED: every Message of its key waits behind the first that failed until its "
        + "Journey is resumed or dismissed.";

    /// <summary>The surface the view reads and acts through.</summary>
    [Parameter, EditorRequired]
    public required IOperatorSurface Surface { get; set; }

    /// <summary>The Send Port's own record: its scope is where the Messages
    /// are listed, its evidence names the last that failed.</summary>
    [Parameter, EditorRequired]
    public required HealthRecord Record { get; set; }

    /// <summary>Raised once an action was taken, for the view to read
    /// again.</summary>
    [Parameter]
    public EventCallback Acted { get; set; }

    // What the surface was told where it asked for the failed Messages and
    // Xmip Storage did not answer; empty otherwise.
    private string Unanswered { get; set; } = string.Empty;

    private List<XmipFailedMessageRecord> Shown { get; set; } = [];

    // The Journeys selected for the action bar, held across the Port's
    // record ticking under the view.
    private Selection Picked { get; } = new();

    private ulong Count { get; set; }

    // Whether a Message shown blocks its sequence: said loud (ADR-0024,
    // amendment 2026-10-27).
    private bool Blocked { get; set; }

    private ulong? Next { get; set; }

    // Where the page shown starts in the Port's queue.
    private ulong From { get; set; }

    // The scope the paging is of: a Port changed under the view starts again
    // from the queue's head, its selection cleared.
    private string? Paged { get; set; }

    private string Counted => Count == 1
        ? "1 Message failed in its Send Port's queue"
        : $"{Count} Messages failed in its Send Port's queue";

    /// <inheritdoc />
    protected override void OnParametersSet()
    {
        if (!string.Equals(Paged, Record.Scope, StringComparison.Ordinal))
        {
            Paged = Record.Scope;
            From = 0;
            Picked.Clear();
        }

        Read();
    }

    // The page from From of the Messages that failed at the Port's scope,
    // following each next place past stretches that held none; the one the
    // evidence names only where the surface cannot list them.
    private void Read()
    {
        XmipFailedMessageList failed = Surface.FailedMessages(Record.Scope, From);

        Unanswered = failed.Failure;

        if (Unanswered.Length > 0)
        {
            // Asked and not answered: said, and nothing offered — neither the
            // list, which is unknown, nor the evidence's history.
            Shown = [];
            Count = 0;
            Blocked = false;
            Next = null;
            return;
        }

        if (!failed.Listed)
        {
            Fallback();
            return;
        }

        ulong at = From;
        ulong? next = NextOf(failed);

        while (!HoldsAny(failed) && next is { } further && further > at)
        {
            at = further;
            failed = Surface.FailedMessages(Record.Scope, at);
            next = NextOf(failed);
        }

        // A next place that does not move on is the queue's end, not a page.
        List<XmipFailedMessageRecord> shown = [];
        ulong count = 0;
        bool blocked = false;

        foreach (XmipFailedMessagePort port in failed.Ports)
        {
            shown.AddRange(port.Messages);
            count += port.Count;
            blocked |= port.Blocked;
        }

        Shown = shown;
        Count = count;
        Blocked = blocked;
        Next = next > at ? next : null;
    }

    // Whether any Port of the page holds a Message.
    private static bool HoldsAny(XmipFailedMessageList failed)
    {
        foreach (XmipFailedMessagePort port in failed.Ports)
        {
            if (port.Messages.Count > 0)
            {
                return true;
            }
        }

        return false;
    }

    // A surface that cannot list failed Messages: the one the Port's evidence
    // names as the last that failed, unless the evidence says none wait now,
    // on the node and at the Port the scope names, which an action is asked
    // of.
    private void Fallback()
    {
        string? named = FailedMessageReader.FailedIn(Record.Evidence);
        bool waiting = FailedMessageReader.FailingIn(Record.Evidence) is not 0;

        if (named is not null && waiting)
        {
            (string node, string port) = FailedMessageReader.PortAt(Record.Scope);
            Shown = [new XmipFailedMessageRecord(node, port, named, 0, string.Empty)];
        }
        else
        {
            Shown = [];
        }

        Count = (ulong)Shown.Count;
        Blocked = false;
        Next = null;
    }

    private static ulong? NextOf(XmipFailedMessageList failed)
    {
        foreach (XmipFailedMessagePort port in failed.Ports)
        {
            if (port.Next is { } next)
            {
                return next;
            }
        }

        return null;
    }

    private void Page(ulong next)
    {
        From = next;
        Read();
    }

    // An action was taken: the page read again here, and the view told.
    private async Task Done()
    {
        Read();
        await Acted.InvokeAsync();
    }
}
