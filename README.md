# xmip-core-gui

The Monitor's Work Process card uses lifecycle counts, without a rate denominator.
Its shared Desktop/Web history view offers an explicit period choice, elapsed
duration statistics and the runtime's completion outlook. Routing Journey rates
remain separate telemetry. The chosen history period is carried in the Monitor's
`history` query parameter so reloads and bookmarks retain the explicit choice.
Its captions, dates, number formatting and help text are the native resources.
Completion predictions without sufficient evidence
and populations predating lifecycle capture are shown as unavailable
(ADR-0066, amendments 2026-12-17 and 2026-12-18; problem 674).
Configured Storage/monitoring nodes publish retained history independently of the
execution host. Expected finishes currently cover only terminal timers; the
tooltip states the availability assumptions and bounded Instance-window coverage.

The graphical operator surface: a Blazor component library over the Xmip C
application binary interface (ABI),
with two hosts — .NET 11 MAUI on the desktop and .NET 11 Blazor on the web.

One component library, two hosts, zero drift: both render the same components
calling the same ABI, per ADR-0014. What the desktop shows and what the web
shows cannot disagree, because there is only one implementation to disagree
with.

## State

The web host exists: `src/Xmip.Gui.Web`, a .NET 11 Blazor Web App with one
screen over the operator boundary in `xmip_operate.h`. **The landing page is
the cluster and its message path** — Receive, Process, Send, each with its
health and what it moved — because that is what an operator runs. Nodes are
infrastructure and sit at the bottom, for when a stage is red and the question
becomes where. Stated by the owner, 2026-09-05.

Monitor's summary shows the cluster's configured short name, and
skips the intermediate node grouping in its breadcrumbs. Monitor and Topology exclude nodes
whose only roles are operational or monitoring,
their descendants and control-plane links. Declared roles decide this, never names
such as OP1. Nodes that also serve a message stage or Storage stay visible. Monitor
health, counts and drill-downs use the remaining runtime nodes; the source's
membership and gathering status remain intact. Credentials authorize an operator
to adjust a cluster independently of these diagrams (ADR-0052, amendment 2026-12-15).

**The screens are all this repository holds** (ADR-0052). The surface they
read, the scope tree and its rollup, the worst leaf beneath a scope, runtime
discovery and the English live in `Xmip.Surface` beside the Operate model in
xmip-core-operate (`dotnet/Xmip.Surface`), shared with the cli and the PowerShell
module; `Xmip.Gui` keeps the Razor and the role. There is no sample surface: a
host reads a node over gRPC at its operate listener — on this machine at its
local endpoint (`LocalOperator`), on another at its operate address
(`RemoteOperator`; ADR-0014, amendments 2026-10-12 and 2026-10-13) — or a
snapshot a node published (`SnapshotOperator`), and which one is stated in
its `gui.toml`, never guessed. What each answers — topology, the failed
Messages, and that a snapshot is
never acted on — is xmip-core-operate's README,
*What each source answers* (`module/core/operation/operate/README.md`). A scope that is Holding says why beside the
word — the worst leaf beneath it and that leaf's evidence — at the banner, the
stage tile, the node row and every branch of the drill-down; there is no
*follow the error* button, the operator drills or reads the audit.

Frequent views are direct main-bar links, followed by Administration
(ADR-0052, amendment 2026-12-14):

| Menu | Destinations |
| --- | --- |
| Direct links | Topology, Monitor, Instances, DMQ, Subscriptions, Event subscriptions, Reports |
| Reports page | All reports, including Audit; no intermediate catalog menu |
| Administration | View configuration, Cluster configurations, Parties, Secrets |
| Secrets submenu | All secrets; Passwords, API keys and tokens; Private keys; Certificate bundles; Held certificates |
| Held certificates | Operator, Node, Receive/server, Certificate authorities |

The host offers its own tools only where their existing role and platform
rules allow them. View configuration is the published tree; Cluster configurations
opens source files read-only. Administration or Me opens one panel at a time; choosing a destination
or pressing outside closes it. Secrets groups named passwords, keys and other
secrets with Held certificates. Parties opens the shared central identity administration at `/parties`,
where identities name the secrets they present. Each named-secret category filters
the existing listing and fixes the set form to that stored kind; All secrets keeps
the complete listing and kind choice. Password text can hold passwords, API keys,
tokens, client secrets and connection strings. A private key is PEM, and a
certificate bundle includes its private key. Changing category clears an
unsubmitted secret value. Escape closes the innermost open submenu and
returns focus to its button before closing Administration. The current destination
is marked within its menu, and the menu
is marked on the bar. On a phone, menus open across the available width.
The top-right Me menu shows identity, the reported role, current rights and personal
settings. Request rights names the Xmip Administrator Group and remains unavailable
until Service Users and Groups, coupled with Party, provide request delivery and
review. The status bar holds cluster and publication facts.

Desktop and Web show the selected cluster's published test names and stress
level. For example, `HeavyPayload` identifies the transport integrity check
and `brutal` identifies the load. Switching clusters changes both fields.
The header describes the run. It does not report a measured payload size.
An operator arranges the main-bar entries by dragging or by Arrange's keyboard
controls in Me. The Web keeps the order in a cookie, the Desktop in
`preferences.toml` (`BarOrder`, `IPreferenceStore`). An earlier order of
individual views keeps the direct links in that order; report and administration
destinations name their containing entry. Each entry counts once, and missing
entries follow in the default order. The bare address opens the first entry's
destination: Topology by default.
Main links carry explanatory tooltips and accessible names. Monitor's stage
controls expose their selected state and explain the drill; figures and ages
carry full counts and timestamps. Topology provides a text description of
the diagram, accessible node names, traffic tooltips and explained controls
and inspector figures; its Details panel also presents the map as text.
The person icon at the bar's end opens identity, rights and
personal settings (`MeMenu`; ADR-0052, amendment 2026-12-15). Escape, Me
again or a press outside closes it. Personal preferences follow identity
and rights, each a row of choices with its tooltip, the
one in force pressed, kept by the same store, a cookie each on the Web and
a table each in `preferences.toml` on the Desktop (`Choices`; ADR-0052,
amendments 2026-11-12 and 2026-12-08), each row's name saying in its
tooltip what it is: the *Theme*, the system's, light or dark; the *Accent
Color* of whatever is chosen, active or primary, Green, Monochrome — black
on white in the light theme, white on black in the dark — Blue, Teal,
Violet, Pink, Brown or Yellow, each shown in its own color, the logo the
brand's green whatever is chosen. *Visualize Integration* is an icon toggle
at the right of the main bar, immediately left of Me, available in every view
(the owner, 2026-12-16). Its pause
icon offers Off while On; its play icon offers On while Off. Its tooltip and
accessible name carry the current On/Off state, and the tooltip explains the next action.
Off stops visual movement across Monitor, Topology and the other views;
health and counts continue updating. Traffic pulses stand along their lines.
The saved choice still belongs to the person, and reduced motion is honored.
*Navigation*, Arrange and Reset, follow. Choosing Arrange closes the panel,
and choosing it again ends arranging. Me contains no administration
destinations. No label of the bar wraps: where the bar runs out of room its
entries wrap onto further rows, whole links moving down, the logo first and
Me at the bar's end (the owner, 2026-12-08: *Better if the whole row
splits into multiple rows than just a header, link*), and on a phone the
settings open as a sheet at the screen's foot.
Directly on the main bar: **Monitor**, at `/monitor`, the board that follows
Receive → Process → Send; **Dead Message Queue**, shown as *DMQ*, the
accepted Messages no Subscription matched, the one view where something
waits on a person (ADR-0052, amendment 2026-10-01); **Topology** (ADR-0052,
amendments 2026-09-14 and 2026-09-18); **Instances**, what each Work Process
holds, as BizTalk's console shows its Orchestrations' instances (ADR-0066,
amendment 2026-11-25); **Subscriptions**, what a published Message is matched
against, a Xmip Journey created for each match (ADR-0013, amendment 2026-09-30); **Event
subscriptions**, who hears what Xmip did (ADR-0065, amendment 2026-09-29);
and **Reports**, every Report in one alphabetical list by name, each with a Report or a Probing
report icon (ADR-0072, amendments 2026-11-10 and 2026-11-12), the Audit
Report opening at the **Audit**, what every Xmip program recorded (ADR-0062,
amendment 2026-09-29), at `/reports/audit`, the bar's Reports the view in
force there (the owner, 2026-12-08: *Audit should only be under Reports, it
is a Report of type*). Opening Regulation offers every runtime-listed regulation
as an individual selection with its own address and tooltip. The current
selection is marked. A host without a cluster configuration still offers
the selections and explains where the Report can run; it invents no result.
Checkboxes also select some or all regulations for one run. Select all,
Clear and Run selected operate on the runtime's choices; each selected
regulation has a separate collapsible result or refusal, with progress
during the run. Stop ends the run after the current regulation and keeps
completed results. Native probes are awaited away from the UI thread;
navigation cancels and drains the run. Single-regulation links remain available beside the boxes.
Reports use the selected cluster's associated configuration file, with its own
node choices. A default node configured for another cluster is never carried over.
Closing or changing the cluster clears the displayed results and ends queued probes.
An uploaded configuration without a file on the Operations host explains why
native reports cannot open it; it never falls back to another cluster's file.
In Administration: **View configuration**, the classic tree,
holding still; and **Secrets**, what a Location presents to the party it
connects to (ADR-0014, amendment 2026-10-30), the least visited and the
most sensitive — the Subscriptions, the Dead Message Queue, the Instances,
the Event subscriptions, the Audit, the Reports and the Secrets described
below. A
scope reached in one leads to the same scope in the others, written in one
place, `ScopeLink`: a Configuration row to the Monitor's drill and to the
same thing on the Topology, the Monitor's drill to the Configuration row, a
node on the Topology to its drill and, beside the canvas, to both. The tree's
first row is the cluster and nothing heads it twice; a row's kind is what the
publisher's topology says the thing is — cluster, node, stage, endpoint —
where one is published, and otherwise what the scope ends at: a kind beneath
a node begins a stage, and a name of the kind the stage configures is that
kind — a Receive Location, a Subscription, a Send Port. A scope names each
thing by kind and name, `<node>/ReceivePort/Orders/ReceiveLocation/In`, a
name encoded as the scope needs; a row and a crumb read a kind by its title,
*Receive Port*, and a name as configured (`ScopeIndex.Label`; ADR-0027,
amendment 2026-12-09). The tree puts each kind beneath a node in the order
the message path runs its stage — receive, process, send — and by name
within one. In the tree a branch that is not fine names the leaf
that explains it and links to that leaf's row, with the way to it standing
open. The Topology is always what is configured and what is observed,
together; there is no switch between them. It opens on the cluster's nodes and
the traffic between them, and the drill is in the address
(`/topology?focus=node/RX1`): every node on the canvas is a link, open where
something is beneath it and its configuration where nothing is, so cluster to
node to stage to endpoint is a chain of addresses. Above the canvas it says
neither how long ago it was observed nor the cluster's name, the status
bar saying the cluster and where the records come from: at its top it draws no trail, and drilled, its trail begins at *Topology*,
the way back to the top (ADR-0052, amendment 2026-12-08). Each used line shows
only its traffic count. Its tooltip carries the rate, relationship and evidence;
an unused configured path stays subdued and solid without an inline sentence.
The inspector lists every link
within the open node with its origin (ADR-0052, amendment 2026-09-25). A line
is selected by a click or from the keyboard: each is a button in the tab
order, named for its pattern and its ends and taken by Enter or Space, and
each link's ends in the inspector's Traffic list is a button that selects the
same line as text. A selection is the link's id: each publication is read
for it again, so the inspector says what passes over the line now, and it is
cleared only when the link is gone. The diagram starts at readable size in
its own scrollable canvas. Zoom in and out change its size; Fit shows the
whole map. The zoom stays put across publications. Details and the legend
start collapsed so they do not squeeze the drawing. Selecting a line opens
Details automatically; it can be closed without changing the map. On a
phone, the text inspector remains the view. Monitor cards and rows wrap
long values within the window instead of widening the page.
Every view follows its cluster's change
feed (`ClusterView`); a feed that ended on its own — a source that was not
there yet — is begun again on the view's next parameter change. Open at a
node, the canvas is that node framed with what is beneath it, and nothing
beside it; traffic leaving it runs to one marker labeled *outside*, and the
inspector names that end the same way. Where the publisher draws Parties
(ADR-0052, amendment 2026-09-29) the cluster reads left to right as the
streams run: a Party that sends stands left of the nodes it sends into, one
delivered to right of the nodes that deliver to it, and the nodes between in
columns by their links; opened, a Party is drawn where it stands, selected,
and the inspector lists every transport it uses with its state. A Send Port
or a Receive Location, opened or ticked in the inspector's list, is an
object the action bar takes (ADR-0052, amendment 2026-12-09): its Pause and
Resume are its type's own, taken at the door of the node that runs it, which
holds it so it takes no new work (ADR-0014, amendment 2026-12-09); Pause is
greyed where it is paused already, Resume where it is not paused. The
Monitor counts and lists the nodes
the publisher draws as nodes (`IOperatorSurface.NodeScopes`), and its crumb at
the root leads to the tree from its top. What a topology kind, origin or
pattern is called — its word, which styles it, and its name, which a person
reads — is `observe::topology`'s, asked of the runtime through `English`;
the view keeps no word list of its own. A node's membership of its cluster
is a record beneath it like any other, `<node>/membership`, so a node whose
save is not its peers' is Stressed there, in the runtime's words naming the
members on another save, and one whose node has a later start as its
member is Done there, naming that start (ADR-0056, amendment 2026-11-20);
either stands under *Needs attention*, Web and Desktop alike (ADR-0031 and
ADR-0056, amendments 2026-11-13).

**Every view drills to the problem, and the drill is in the address** (the
owner, 2026-09-26: *it is all about solving the problem*). The Monitor's drill
is `/monitor?scope=<scope>`: it starts at the cluster the publisher publishes at
(`IOperatorSurface.Root`) and never at the root above it, its crumbs, rows,
node rows and *Needs attention* rows are links, each row carries its figures,
and at a scope that has a record of its own — a Location's verdict, or the
leaf at the bottom — that record stands whole above what is beneath it.
A *Needs attention* row whose stage pauses and every node's row carry
Pause, or Resume where the scope is paused — a scope's acts, which stay the
operator boundary's (ADR-0052, amendment 2026-12-09, clause 8) — each
saying what it does as its tooltip and asked through the one gate; what it
came to is said above that section's rows, a refusal in red (`ActAnswer`,
the line the subscriptions views say an act's answer in too). Every role
sees them, greyed with why as the action bar greys an act
(`ActSaid.Greyed`): over a surface that declines every act in its words,
for an Observer in the gate's, and a greyed press asks nothing. The demo
of 2026-12-09 found the node rows' in a column of no width and the answer
dropped. Beneath a row's six figures stands the pressure on what a node bounds
(`PressureLine`; ADR-0076 clause 5), each published figure carrying its
meaning as its tooltip, the runtime's words (`PressureFigure.Meaning`,
`observe::Figure`'s description), and a mood's word carries what it means,
`observe::Health::meaning` (`English.MoodTooltip`), and its evidence as its
tooltip, the `Why`'s mood its meaning, and the Topology's inspector and
canvas the same; a pressure mood at
`<node>/pressure/<resource>` is a row of
the drill like any other, so it leads from a Stressed resource to its
evidence and the figures that made it so. A
Holding scope's `Why` names its worst leaf as a link to that address, on the
banner and in the Topology's inspector (its open node's *Problem* and each
thing beneath it), so the cause is one click from wherever it is named; the
Configuration tree's *problem* link opens the tree down to the same leaf. A
stage card counts what was taken on its own stage (`IOperatorSurface.Stage`)
and names each thing of the kind configured there — every Receive Location,
Subscription or Send Port, on every node (`Locations`, from
`ScopeIndex.Configured`) — never the cluster's sum or the leaves beneath it.
What a card says a stage is moving is the rate
per second the one `FigureWatch` in `Xmip.Surface` gives between two
publications, the prompt's own, and written by `English.Flow`. Above a view's data
stand only what the operator acts on: the cluster chooser, where the host
holds a cluster (`ClusterChooser`), with a local close × for each, and the filter.
The chooser's tooltip says `Cluster: <filename>, <full path>`, while its
button keeps the short name. It uses published filename metadata or the host's
associated cluster configuration. The bar that
named the view a second time is gone. **What a view stands on is the status
bar's**, fixed at the window's foot on every view, Web and Desktop alike,
whatever is scrolled or opened (`StatusBar`; ADR-0052, amendment
2026-11-25; the owner, the same day: *that should be on a status bar at the
bottom of the page*): the cluster in view, by the short name its file declares,
with its tooltip (`ClusterNamed`; ADR-0028, amendment 2026-11-28), as the
drills' cluster crumbs say it too; the source; and what the run was
started with, where its publisher says. It reads the cluster the address
names and follows its change feed as the views do (`ClusterView`); a fact
too long for the window scrolls the bar sideways, and the page keeps the
bar's height clear at its foot, so nothing stands behind it. Each cluster
in the chooser is read through a surface of its own
kind, and where it is local or remote at a node that gathers its cluster's
view — a node declaring the monitoring role — the source says, after where
that node is reached, what the view says of itself: the cluster, gathered by
which node, and how many of its nodes it reached, the runtime's words and
never the GUI's (`GatheredClusterViewTest`), on the Web and the Desktop
alike. A cluster whose node has not answered yet is named in the chooser
when it first publishes. Both hosts draw their views in one frame, `Frame`:
the theme over it, the navigation above, the view and the status bar. The
navigation is one component for both hosts, `TopNav`: seven direct links, Administration and
the personal Me menu. The shared navigation catalog owns every
destination's label and order; the host supplies which native administration
tools its current role and platform offer. The filter box and what it narrows are the views'
base, `ClusterView`, once. Every link a view writes carries the cluster
(`Carry`, `ScopeLink`), so a link reproduces the view.

**The Audit view** (`/reports/audit`, under the Reports since 2026-12-08,
a quick Report; the owner, 2026-09-29: *audited entries in the
clusters. Drill-down, sorting and filtering*) reads the records every Xmip
program audited, through `ProgramAudit.Read` in `Xmip.Surface` and the audit
capability's one reader and query behind `xmip_audit_read_v1` — the page
filters, sorts and pages nothing itself. Who a record is, is the location its
process declared (ADR-0053 clause 3): the drill runs cluster → node → program
→ one record, and a program that declared none — a cmdlet, this host — stands
under its host; nothing is read out of a program's name. Each level lists the
groups one step down with their counts, errors and warnings, then the records:
time (UTC), node, program, action, phase, severity and summary, newest first,
a column's head sorting by it and again the other way. The filters are the
scope pattern box every view has — the one wildcard, `node::wildcard`,
over each record's location — and severity, action and a time range beside
it. Everything is in the address (`/reports/audit?location=xmip:///CL1/node/RX1&
severity=error&sort=action&order=ascending`), so a link reproduces the view;
a page draws 200 rows and links the next and the previous (no `Virtualize`,
which prerendered a blank spacer). A record opens whole, every property with
it. The view reads the selected loaded cluster's audit through its authenticated
Operations connection. Its node reads the configured audit sink and confines
queries, including record lookups, to that cluster. A source without an audit
connection says so; the Operations computer's records are never substituted.
Reads run away from the renderer, and a cluster change discards late results.
Refresh reads the current selection again. The
Monitor's drill links each scope to its audit beside its configuration.
*verify chains* beside the count (`verify=yes` in the address) walks the
audit chain of each writer of the records matched — a node's location, or a
program's name — whole, and lists one sentence for each: OK and how many
records, or FAILED and the first place it breaks, a record deleted, changed
or out of order (ADR-0070 clause 5) — and after them one for each part of
the file that is not a whole record: FAILED for a record whose write was
interrupted, which the next append kept as written and sealed, in no chain;
UNFINISHED for the file's end, a write still going on or not yet sealed. It
reads no payload and changes no record. Connected audit reads and verification
require the Operator permission granted by that cluster.

**The action bar** (`ActionBar.razor`; ADR-0052, amendment 2026-12-09; the
owner, 2026-12-09: *An Action can be done to an item that can be handled,
regardless how it is found*). A view only finds objects; an action belongs
to the type of an object, so no view keeps an act of its own. What is
selected in a view — the rows ticked (`Pick.razor`, `Selection`) or the one
opened — goes to the one bar every view shares, which groups it by type,
mixed types each a group of their own, and shows every action each type
declares, read once from the runtime (`RuntimeLibrary.Rules.Actions`,
`xmip_operate.h` section 30). One that does not apply is greyed, its reason
its tooltip: the runtime's preview per object (*not while it is paused*),
an action that is no act in its own words (a Configure, an Outside, one not
yet available), over a surface that declines every act its words — a
snapshot is never acted on, read from what the surface says it takes
(`IOperatorSurface.Declines`) and never its kind, so a press asks nothing;
the demo of 2026-12-09 found every act drawn over a roll's snapshot and
each press refused — and for a role that may not act the gate's refusal
(`ActSaid.Greyed`, the one rule the Monitor's Pause and Resume grey by):
every role sees every action, only an Operator takes one. Chosen, an action shows
its preview, the one sentence it asks and every object, those it does not
apply to with why, and waits for **Confirm**. Confirmed, it is taken once
per type through the one gate, each node asked once with every object of its
own, each carrying the state it was found in, so its node refuses one that
moved since, nothing done (`IOperatorSurface.Act`, declined over a snapshot,
which is never acted on). What came of each object is said beneath, one line
each, and recorded in the host's audit, one record each, under its type and
the action's word: `message.replay`, `journey.resume`, `journey.dismiss`,
`subscription.pause`, `subscription.resume`, `event.pause`, `event.resume`,
`event.remove`.

**The Subscriptions view** (`/subscriptions`; the owner, 2026-09-30: *a
Subscription view, for all subscriptions per cluster, with pause and resume,
but not remove. That is handled with the TOML configuration files*) lists
every Subscription the cluster's nodes route by, through
`IOperatorSurface.Subscriptions`: its configured name, the cluster and the
node, its filter — what it subscribes to — and where it leads, the Work
Process or Send Port it routes a Message to; then its state, active or
paused, what it picked up, what it holds and since. A paused one is the Paused
mood, painted as the Monitor paints it and said in words. It drills cluster →
node → one Subscription by name, a column's head orders by it and again the
other way, and the pattern box narrows over each one's node and name — all
`SubscriptionQuery`'s, all in the address (`/subscriptions?location=
xmip:///CL1/node/RX1&name=edi`). The one opened shows its configuration exactly
as the TOML says it, the file it comes from, the Xmip Application that draws
it, and who paused it while it is paused. A Subscription's actions are in
the action bar, over the rows selected and the one opened: Pause where it
picks up — what it matches is held, not picked up, and nothing is lost —
and Resume where it holds — what it held is picked up, oldest first — each
taken by the node that routes by the Subscription, written to Xmip Storage
between (ADR-0014, amendment 2026-11-13). There is no Remove anywhere, and
the view says so in words (`SubscriptionRecord.Configured`): a Subscription
is added and removed in the TOML configuration of the Xmip Application that
draws it (ADR-0013, amendment 2026-09-30).

**The Dead Message Queue view** (`/dead-messages`; ADR-0052, amendment
2026-10-01) lists what each node's Dead Message Queue keeps, through
`IOperatorSurface.DeadMessages`: every accepted Message that no Subscription
matched, kept in the Ledger with its receive context — when it was received,
its identifier, the cluster and the node whose queue keeps it, the Receive
Location it arrived at and how many Subscriptions declined it, the oldest
first; a node publishes its oldest hundred. Where the node publishes that
Location — found by its node and its name among the Receive Locations the
index lists, beneath a Receive Port or not — the entry says from where the
Location took it and that no Subscription did, in the runtime's words. It is
not a dead letter queue: a
failed Message never goes there, so an entry is no mood and its row is not
painted. It drills cluster → node → one Message, a column's head orders by
it and again the other way, and the pattern box narrows over each one's node
and Message — all `XmipDeadMessageQuery`'s, all in the address
(`/dead-messages?location=xmip:///CL1/node/RX1&message=<id>`). The one opened
shows its gate verdicts in the order they ran, its promoted properties and
every Subscription asked and why it declined, in the order asked. A Dead
Message is a Message with no Journey, and Replay is the Message's action, in
the action bar over the rows selected and the one opened — once a
Subscription is added or fixed, the Message is routed again against the
node's Subscriptions of now, a Journey created for each match and the entry
taken out; one that still matches nothing stays. It is taken by the node
whose queue keeps the Message, and greyed with *has Journeys* on a Message
that has them.

**The Messages that failed** (runtime-model.md section 13; ADR-0013) are
listed and acted on where the Monitor shows them: a Send Port's own record,
at `<node>/SendPort/<Port>`, says in its evidence what the Port sent, what
failed, how many failed wait in its queue and the last that failed and why.
Drilled to that scope, every Message that failed there is listed with its
identifier and why — read through `IOperatorSurface.FailedMessages`, a page
at a time from Xmip Storage in the node's process with More for the next,
or the oldest hundred a snapshot's publication carries — and how many wait
(`PortFailures.razor`). Each is its Journey, selected for the action bar:
Resume — sent again, its tries begun anew — and Dismiss — given up, written
Dismissed and taken out of the Port's queue — each previewed and confirmed
as every action is. A page the node read empty with a next place
is followed until failed Messages or the queue's end, and paging starts
again at the queue's head when the Port in view changes. A surface that
answered is taken at its word, an empty answer included; only a surface that
cannot list failed Messages offers the one Message the evidence names as
the last that failed (`FailedMessageReader.FailedIn`), and not where the
evidence says none wait in the queue now (`FailedMessageReader.FailingIn`).
Where the surface asked and Xmip Storage did not answer, the view says the
`FAILED:` sentence and offers nothing. Each action is taken by the node that
sends the Port.

**The Instances view** (`/instances`; runtime-model.md section 22; ADR-0066,
amendments 2026-11-25 and 2026-12-09) lists the Instances of each Work
Process, Receive Location and Send Location, through
`IOperatorSurface.WorkProcessInstances`: per Definition and the node that
runs it, named by that Definition's Xmip URI, its kind a link that chooses
that kind, each Instance by its complete Xmip URI — the cluster, the node
that runs its Definition, a Location's Port, the Definition by its kind and
name, then its identifier,
`xmip:///<cluster>/node/<node>/WorkProcess/Order in parts/Instance/0198…`,
the runtime's steps (`XmipUri`), each step a link to every Instance at or
beneath it, its tooltip saying what the step is, the identifier opening the
Instance (ADR-0066, amendment 2026-12-09; the owner: *A guid does not tell a
person what it is. A complete Xmip Uri does, drillable*), in the list, the
one opened and its crumbs alike — with its state: running, waiting, failed,
dismissed or completed; when it
started and how long it ran, what it waits for and until when, each
Correlation it holds a key in, its own values and its path, each node a
Message of it took a step on, `RX1 › WP1 › TX3`, its tooltip each step in
the runtime's words, `sent by Billing through BillingHttps on TX3` (the
owner, 2026-12-08: *jumps between processes or nodes is instructive*), in
one table,
newest started first; a click on the name, state, started or duration
heading sorts by it, a second click turning the order, the identifier only
breaking a tie, each heading's tooltip saying so (ADR-0066, amendment
2026-12-08; the owner: *The instances, sorted by id does not help*).
Beneath it, the Messages that failed in each Work Process's queue; a node
publishes the newest twenty of each Work Process it runs. It drills cluster →
node → Port → Definition → one Instance, by any step of a URI, all
`WorkProcessInstanceQuery`'s — the runtime's choice, which `xmip instances`
makes too — all in the address, the order too
(`/instances?location=<a step's URI>&instance=<id>`,
`/instances?sort=duration&order=ascending`). The one opened
shows the same, each step of its path a link to the Definition that took it
on its node, and its history of Messages in the
order handled,
each with the Journey of its turn, and, where it failed, why and the Message
whose turn failed it. An Instance has no action of its own: each failed
Message, the list's and the one opened's alike, is its Journey, selected for
the action bar (`FailedJourneys.razor`) — Resume takes the Message's turn
again from where its Instance stood, Dismiss ends that Instance — each taken
by the node that runs the Work Process.

**The Event subscriptions view** (`/event-subscriptions`; the owner,
2026-09-29: *a view of event subscriptions. Subscriber, Cluster, Node, Action.
One should be able to pause, resume and remove event subscriptions*) lists
every Event subscription the cluster's nodes hold, through
`IOperatorSurface.EventSubscriptions`: the subscriber, a Party; the cluster and the
node whose hub holds it — the one its subscriber connected to, not the one it
hears, for it hears the matching Events of every node of the cluster (ADR-0065,
amendment 2026-10-02), and the links that carry them between nodes are the
cluster's and never listed; the action it subscribes to; then its state, queued
against capacity, delivered, missed and since. Above them, read-only, one line
for each member a node there does not hear — *RX1: not hearing `<node>`
since `<time>`: `<why>`*, `EventSubscriptionQuery.Line` — with no act, so no
Event is missing silently. A paused one is the Paused
mood, painted as the Monitor paints it and said in words. It drills cluster →
node → one Event subscription, a column's head orders by it and again the
other way, and the pattern box narrows over each one's node and reach — all
`EventSubscriptionQuery`'s, all in the address (`/event-subscriptions?location=
xmip:///CL1/node/RX1&id=2`). An Event subscription's actions are in the
action bar, over the rows selected and the one opened: Pause or Resume, and
Remove — asked at a node's door, where the node refuses it today, since the
hub that holds an Event subscription is another process's (open problem
303) (ADR-0065, amendment 2026-09-29). The three views share their pieces —
the drill's crumbs
(`DrillTrail`), the nodes one step down (`NodeGroups`), the sortable head
(`SortHead`), what an act came to (`ActNotes`, `ActAnswer`, `ActSaid`, the
Monitor's Pause and Resume saying theirs in `ActAnswer` too) — so they
cannot drift apart.

**The Secrets view** (`/secrets`; ADR-0014, amendment 2026-10-30) lists the
secrets a node keeps — what a Location's `secret = "<name>"` names
(ADR-0019, amendment 2026-10-29) — through `IOperatorSurface.Secrets`: each
by its name, its kind (password, key or certificate), when it was last set
and by whom, and never a value, which no surface reads back out. A time is
shown where the person is, in the zone and the culture of the machine the
view is drawn for, its offset from UTC beside it and the UTC in its title
(`PersonTime`); every record keeps UTC. A secret is a node's, so the view
stands at one node: the one the surface reaches, or the one the address
names (`/secrets?location=xmip:///CL1/node/RX1`), and where the publisher draws
more than one each is a link. An Operator sets a secret, or replaces one of
the same name, by its name, its kind and its value — typed into a password
field or read from a chosen file, a key's or a certificate's PEM, a mebibyte
at most (`SecretSet.razor`). The value is never echoed, and the field and
the file are let go before the act is raised, so the page holds no value
once handed on. The set goes through `IOperatorSurface.SetSecret` behind
the one gate (`GatedOperator`) as the proven caller, and is recorded in the
host's audit as `secret.set` with the secret's name and kind, never its
value. The listing is asked as the view opens, as it moves to another node
and after each set, not at every tick of the publication. An Observer is
told the secrets are an Operator's and shown neither the listing nor the
act, as the node's own rule has it; a surface that reaches no node — a
snapshot — says so in words.

**The Reports view** (`/reports`; ADR-0072, amendment 2026-11-10; the owner,
the same day: *I want a list of reports, Firewall and what not, Quest. I just
want the user to know that a report may go quicker than a report based on
quests*) lists every Report in one list: the runtime's, through
`ReportCatalog` in `Xmip.Surface` and `xmip_report_v1` (`xmip_operate.h`
section 25), and the view keeps no list, kind or word of its own. A legend
comes first: each kind with its icon, its name and what it means — a page
for *Report*, a Report that presents data that already exists; the page
under a magnifying glass for *Probing report*, a Report that presents what a
Quest probes first — plain inline icons drawn in the text's own color, never
the brand or a mood (`ReportKindLabel`). Then a row per Report, in the
runtime's order: its kind's icon alone, its name and meaning the icon's
accessible name and hover text (the owner, 2026-11-12: *Report icon and a
Probing report icon, not the text*), its name, what it covers and what to expect,
for a Quest how long its last probe took, read back from the audit the
runtime recorded the probe in, or *not probed yet*. One not yet available is
listed, muted and in italics, says *not yet available* and links nowhere. A
quick Report another view presents opens at that view, by the entrypoint
of its reader (`ScopeLink.Presented`) — the Audit, the Dead Message Queue,
the Subscriptions, the Configuration tree — and never at a second reader.
One the runtime opens — a quick one it reads, or a Quest's (ADR-0072,
amendment 2026-12-09) — opens here, and the level is in the address:
`/reports?report=<name>` says what it covers, its levels and its parameter's
choices, each a link; `&parameter=<choice>` opens it on the host's
`cluster.xmip` on the node `gui.toml` configures here, or on the one the
address names (`&node=<node>`; each node of the file is offered as a link),
and shows whether it was read or probed, the tally, each state in the
runtime's words with its count, and a row per item with its state and
detail, each column headed by the runtime's word; `&row=<name>` shows one in
full, what was found, what is behind it and the actions that close it. A
Report taking no parameter opens at `/reports?report=<name>` itself. The
Permission, Firewall & Proxy Report, `?report=Firewall%20%26%20Proxy`, probes at once,
a row per crossing every node of the file makes or accepts,
open or blocked, by the firewall, the proxy or both, and the cause: the
firewall's opening or its absence, and the proxy settings the file names
beside it and each node's own `[proxy]`; with how often Xmip attempted it,
how often it was refused and when last, counted from the publication this
view follows, which the probe is given as its TOML
(`IOperatorSurface.Published`), asked when the view probes and never at a
tick (ADR-0072, amendments 2026-12-08 and 2026-12-10). A crossing opened in
full through a proxy is probed through it, an inspecting proxy's
certificate flagged (ADR-0079). The Security Report, a row per node with
its identity contexts and ADR-0022's clauses 3 and 4, the Resilience
Report, a row per part with its single points of failure, and the
Dependency Report, a row per Xmip Application with what it connects and
every gap in it, each read the host's `cluster.xmip` whole (amendment
2026-12-09). What a Report does not answer is left out, never shown as
nothing found. Opening reads and changes nothing, so every role may list
and open, an Observer included; the runtime records each in this host's
audit, a probe as `quest.probe` and a read as `report.read`, and the view
asks again only when the address moves, never at a tick of the
publication. Single openings and regulation batches await the same native
dispatch away from the renderer, using .NET 11 Runtime Async. Navigation
cancels queued openings and discards results from the previous address;
closing the page drains an active opening before host services are disposed.
The native call itself runs to completion. Where that audit cannot be read, every Report is listed all
the same with the runtime's sentence below. The desktop hosts the view
through
`ReportHosting.Add`, over its `SliceDelivery`, the one method its test hosts
the view by too; the web host through `ReportHosting.Named`, on the
`cluster.xmip` its `gui.toml` names as `ClusterConfiguration`, with the node
`Node` names. A web host that names none lists every Report and says where
one opens: on the desktop, on a web host that names one, by `xmip report`
and by `Get-XmipReport`. The phone's remote build carries no
section 25, and the view says so in the runtime's words. A refusal — a
Report that is none, found by the runtime and never by the page, a choice
that is none, a cluster's file with no node — is the runtime's sentence.

`src/Xmip.Gui.Test` holds the pages' tests (ADR-0052 clause 6): bUnit renders
the views over the surface library's own published fixture, the Audit view
over an audit file in the capability's shape, and the Subscriptions, the
Dead Message Queue, the Instances and the Event subscriptions views over a
publication,
each act they ask read back from the host's audit (`ActsAsked`), so what is
asserted is what an operator sees and no surface is faked. The Secrets view and the failed Messages' paging
are rendered over a surface the test composes (`ScriptedSurface`), since no
publication carries a node's secrets. The Reports view is rendered over the
runtime's own list, and its Quests probe the estate's test cluster, the
Reference Environment, read by `TestCluster.Read`, into an audit directory
of the test's own
(`ReportsViewTest`): the legend, each entry's kind and glyph, one not yet
available, a quick one opening at its view on the cluster in view, the last
probe's time, the three levels in the address, the tally and the rows
headed in the runtime's words, a refusal in words — a name that is none in
the runtime's own sentence — the nodes offered, the web host saying where
a Quest probes, and a runtime that carries no Reports said in its words.
The desktop's hosting is `ReportHosting.Add`, which the test hosts the view
by.

The web host itself is started as ASP.NET Core tests one, its own `Program`
over an in-memory server (`WebHeadTest`): the head is rendered interactive on
the server as the routes are, in the one circuit, the host warns of no
section crossing render modes, and the tab's title follows the view the
operator moves to.

Every folder these tests and `src/Xmip.Operations.Test`'s write in is a
`TestFolder`, the one helper every .NET test links from
xmip-core-operate's `Xmip.Surface.Test`, disposed last in the page test's
`DisposeAsyncCore`, the path xUnit calls; the folder no Observer's act
writes in (`Unacted`) is the assembly's, an assembly fixture removed after
the last test. xUnit never calls a page test's own `IDisposable.Dispose`
when it disposes the class asynchronously, so `AsyncDisposalTest`, linked
into both projects, refuses a cleanup written there (ADR-0021, amendment
2026-11-20).

The cluster board follows Xmip's
Receive → Process → Send path. The communication topology aggregates configured
and observed relationships between infrastructure endpoints, then drills through
services, processes, interfaces, ports, protocols and locations. Its animated
movement represents application semantics — request/response, send/receive,
publish/consume, streaming, fire-and-forget, sessions and retries — rather than
decorative packets or an assumed bidirectional flow, and it follows traffic
(ADR-0052, amendment 2026-11-10): pulses ride a line from its sender to its
receiver only where something moved over it, as often as the rate its
publisher stated over its window says, and a node pulses as fast as what
moved through it and is still where nothing did — `Motion` is the one rule,
and the inspector says what moved in words, never a percent. Where
*Visualize Integration* is Off on the main bar, or the reader's system asks for
reduced motion, the pulses stand along the line
and a busy node keeps its ring, so where traffic is still shows; the Desktop
and the Web load the one stylesheet. A System Tests or Systems Tests roll
on virtual machines, `-VirtualMachine`, every node a real node, draws no
line yet: no node publishes what it hands another, and
the roll matches its Parties to endpoints by transport while a real node
names its endpoints by Location, so there only the nodes move (open problem
62). The System Tests' stand-in Parties are one per node facing outside:
`TX-Party 1`, `2`, … send into the receiving nodes and `RX-Party 1`, … are
delivered to by the sending nodes (the owner, 2026-11-13), numbered per side
in the order the nodes they face stand on the map; each label is the
runtime's, which the canvas draws and never writes. A node read on its own
draws its Party lines and moves on them. A
band drawn holds while the rate stays within a fifth of its edges, so a
steady rate read a little each side of one keeps its pulses and its ring.

The map focuses on roles (ADR-0052 and ADR-0056, amendments 2026-11-13; the
owner, 2026-11-12: *We got to straighten out the map. It has to focus on
roles*). Every node stands where the runtime's layout puts it —
`observe::topology::layout`, read through `TopologySnapshot.PlacesAt` for the
node the canvas is open at — by the roles it declares and the order of
`[storage] nodes`, never by traffic and never by a name, as the Reference
Environment map draws the cluster (ADR-0052, amendment 2026-12-05; the
owner, 2026-12-05: *Xmip in center and its RX, EX and TXs*): the
TX-Parties at the left edge and the RX-Parties at the right, outside the
open node's frame; receiving, work processing and sending across the path,
the work processing node centered between the others; a node serving every stage in the combined lane below the path; and
Xmip Storage below the cluster in configured order. On failover the connection,
traffic indicator and role ribbons follow the new primary. Each box stays in
its original position and says
where it stands beneath its label, *Storage, primary* or *Storage,
standby*, the runtime's words (`English.Kind`; the owner, 2026-11-25: *Also
the DS2 standby node is not shown*; amendment 2026-11-25). The canvas
scales the unit square into its
view box (`TopologyGraph.Place.cs`), adapting its width and height to keep
adjacent native positions separated by readable boxes. Lines use the corridors
between columns, with external grids crossed below their boxes; pulses use
that same routed path. A thing given no place stands in
a row along the frame's bottom, in snapshot order. A line says how its two
ends are related (*Related by its
role in the cluster, not by name*): `writes into`, `hands work to`, `copies
to`, each the runtime's name, before its figure — `copies to · 48,213 · 310/s` —
and traffic no relation explains says its figure alone. Operation-only nodes
and control-plane links are excluded by ClusterDisplay. Published subscription
bindings define conditional hand-overs between their configured nodes, including
direct receive-to-send routing. A Work Process is optional.

External lines measure Streams at the Receive Location or Send Port (for example
`5S/s`). Receive processing turns an accepted Stream into Messages. Routing
determines each Message’s Journeys. Internal lines show attributed Journeys
(for example `12J/s`). The tooltip spells out the unit and shows payload throughput.
One Stream debatched into three Messages still counts once on the external line,
even if each Message matches two Subscriptions.

Older publications
without these bindings retain their role-based relations. The words say the
Xmip Storage a hand-over goes through, and what a
Storage node measured riding it. Storage access from all stage nodes shares
one visible cluster connection per active store, with writes
into Storage and work taken from it in their actual directions
(`observe::topology::relate`; ADR-0052, amendment 2026-12-15).
The legend names the patterns and
the message-path relations, each saying on hover what its line means
(`English.Meaning`, the runtime's `observe::Pattern::meaning` and
`Relation::meaning`), and stays at the view's foot like the status bar: a
wide window's view fills the window, its drawing scaled to the room above
the legend and its inspector scrolling on its own, and a narrower one's
legend sticks above the status bar while the page scrolls (ADR-0052,
amendment 2026-12-08). The inspector's Traffic list says each
link's relation, what passed, its origin and its evidence. Every node of the
cluster says on hover what it is for, each role it declares with its
meaning, a line each (`English.Purpose`, the runtime's
`node::NodeRole::purpose`), on the Topology in its title and on the Monitor's
node rows, Web and Desktop alike (*There has to be a tooltip, regardless of
Web or MAUI. what are nodes purpose*).
The snapshot surface reads this model, and a System Tests roll publishes it: the cluster, its nodes, the
stages of the message path each node runs — receive, process, send — one
endpoint per transport beneath a receive or a send stage, each drawn thing's
id in the stage's words and its scope the kind's (a stage's that of its first
kind, `<node>/ReceivePort`; an endpoint's its own), and the handoffs
between the nodes, receive to process to send — every pair the roster
configures, and every pair a handoff was delivered over, each link's volume
its hops and its rate their rise per second over the roll's window of the
last thirty seconds; the shared store
is drawn when a node ran a test over it (ADR-0052, amendments 2026-09-14,
ruling 3, and 2026-09-19). A snapshot that carries `[run]` says what the run was
started with — tests, cluster, nodes, their Node capabilities, the level — in one line
on the status bar beneath every view.
A source that publishes no topology is said so plainly on the view; a node
run from configuration publishes its Locations and Work Processes. Xmip
draws what is configured and what is observed and infers nothing from
a socket. Both views subscribe to the shared
operator change stream rather than running independent refresh timers. Blazor
carries resulting renders to the web client through its existing SignalR
circuit; the desktop uses the same Razor components and notifications.

Monitoring is not yet a designer; it shows what Xmip moves and which systems participate. What the market makes of that is `doc/planning/market-position.md` in the estate.

The look is the logo's own green, the lime, `#75c93b` (the owner, 2026-09-12),
`--brand`: the logo and the mark are images in it, and no setting reaches
them. The accent, for whatever is chosen, active or primary — the view in
the top bar, a selected stage, a hovered row, a primary button, a link, the
lines and the movement in the topology — is the operator's *Accent Color*
in Settings, the brand's green unless Monochrome, Blue, Teal, Violet, Pink,
Brown or Yellow is chosen (the owner, 2026-12-08: *the logo shall always be
green but the rest should be configurable*, and *The accent colors offered
are too few, Black on White (inverts depending on Dark Mode or not, call it
monochrome), blue, brown, yellow*; ADR-0052, amendment 2026-12-08). It is
never a mood; the moods keep the colors ADR-0041 maps them to, and Fine is
the same family as the brand's green. `xmip.css` holds the tokens,
`--brand` and the accent's five: `--accent` on the page; `--accent-bar`,
the accent on the ink bar, ink the text on it; `--on-accent`, the text on
the accent's ground; `--accent-deep` for text on paper; and `--accent-tint`
beneath text. The bar's and the text's follow the accent by one rule, and
Monochrome alone sets them apart: black on white in the light theme, white
on black in the dark, white on the ink bar. One rule per color on
`data-accent`, each at WCAG AA in both themes (`AccentStylesheetTest`), and
nothing else names a color.

Two hosts, one library. ADR-0014.

**The configuration tool has two faces** (ADR-0014, amendment 2026-09-10):
operators run the MAUI executable; developers edit the same node configuration
in VS Code. The extension is the nested technology repository
`vscode/` (xmip-core-gui-vscode): a Rust language server, `xmip-lsp`, over the
same `xmip_validate_v1`, with a TypeScript shell — the one place in the estate
that has any.

**Web** — `dotnet run --project src/Xmip.Gui.Web`, then open http://localhost:5087.
The web GUI offers what the desktop offers, by role (ADR-0014 and ADR-0052,
amendments 2026-09-14): an Observer watches, an Operator also acts on what it
selects — pauses, resumes, replays, dismisses and removes — and sets a
secret. It starts no node. The role is
the caller's, not the host's
(ADR-0009, amendment 2026-10-06): each browser is the caller its connection
proved — the subject of a client certificate the host checked, over this
machine's loopback as from anywhere (ADR-0009, amendment 2026-10-21) — and
one nothing proved watches and acts on nothing; the desktop's caller is the
user running it. Both hosts grant a caller a role
by one rule, `RoleAssignment` (in `Xmip.Surface`):
`Role` in `gui.toml`, else `XMIP_ROLE`, is every proven caller's, and a
word that is no role is Observer; stated by neither, the directory named by
`Directory` answers, and with none the role is Observer. The one directory
built is `tester`, the System Tests' fake directory, which allows the user the
host runs as — as the runtime read it from the operating system — every role;
`Start-XmipOperationWeb` names it for a host over a System Tests roll, and
`Start-XmipOperationWeb -Desktop` for the desktop over one, in the `gui.toml`
it writes beside the app (ADR-0028, amendment 2026-12-05). Every
act — pause, resume, remove, replay, dismiss — from a browser or the
desktop passes one gate, `GatedOperator` over the runtime's
`xmip_act_admitted_v1` — the gate a node's operate listener asks of an act
from another machine too — as its caller, carried as the handle the runtime
holds it by (`RoleContext.Caller`, a `HeldCaller`): a browser's circuit's own,
the desktop's the account the runtime proved for this process
(`RoleAssignment.ProcessCaller`): taken only where the caller's role may act,
never under a name the caller or the host gives, refused in words otherwise,
and audited as that caller either way (ADR-0009, amendments 2026-10-03,
2026-10-06 and 2026-11-01).

It speaks Transport Layer Security (TLS) beyond this machine (ADR-0063 clause 1). Plain http is bound on
loopback only — the one exception, which the host says in its log and as an
audit record where it binds it — and any other address in
`[Kestrel.Endpoints]` is `https://`, presenting the PEM certificate and key
`gui.toml` names as `Certificate` and `PrivateKey`. It asks a caller for
a certificate and verifies one presented against `TrustAnchor`, which https
needs; a browser may decline and reads the pages. Plain http beyond
loopback, or https with no certificate or no anchors, is refused before the
host listens (`SurfaceBinding` in `Xmip.Surface.Relay`, over the one rule in
`Xmip.Surface`'s `SecureSurface`). The TLS is Xmip's own:
`UseSurface(Protection.Tls, …)` binds every https address on the runtime's
listener (`xmip_operate.h` section 21, `xmip-core-library-tls`), and Kestrel
serves HTTP/1.1 over what it hands over, never its own HTTPS; there is no
HTTPS redirection, since Kestrel names those addresses `http://` and the
plain one left is loopback's. Every response carries a strict content
security policy with a nonce of its own (`UseXmipContentSecurity`,
`ContentSecurity` in `Xmip.Surface.Relay`): scripts only from the host and
the import map `App.razor` marks with that nonce, styles only from
`xmip.css`, never an inline `style=` (the topology's node activity is a
class), never framed. Over a
System Tests roll, `Start-XmipOperationWeb` serves `https://127.0.0.1:5087`
under the System Tests' authority and `-Tester <person>` names the tester's
operator certificate (`Xmip:Tester`).

**Desktop** — `dotnet run --project src/Xmip.Operations -f net11.0-windows10.0.19041.0`.
A native window; needs the maui-windows workload. Over a snapshot or a
node's local endpoint, at the estate's root, `Start-XmipOperationWeb -Desktop
-Snapshot <file>` (or `Get-XmipTestStatus | Start-XmipOperationWeb -Desktop`)
builds it and starts it over them, naming them as `Clusters` in the
`gui.toml` it writes beside the executable. The same host is the
phone app (ADR-0014, amendment 2026-10-14): `-f net11.0-android` builds it
for Android (the maui-android workload, the Android SDK and NDK and
Microsoft's OpenJDK 21), and `Build-XmipService -Remote Android -Package apk -Address <host:port>`,
at the estate's root, makes the APK a person side-loads, signed with the
Android SDK's debug key (ADR-0014, amendment 2026-10-22); and
`net11.0-ios` is a target only on macOS — built by hand there alone, for
the simulator (`Build-XmipService -Remote iOS` makes the runtime's
xcframework first), not signed, not run. On a phone it
reads `Resources/Raw/gui.toml`, shipped inside the app, follows one
node remotely (`Surface = "remote"`, nothing else) with its certificate
files under the app's data, and is an Observer: it acts on nothing. Its
key is made in the phone's keeper and never leaves it — the
Android Keystore (StrongBox where the phone has it) or the iOS keychain's
Secure Enclave — and the desktop's in Windows CNG, the TPM where the machine
has one (ADR-0034, amendment 2026-10-15): the Certificate page, on both,
makes the request over the kept key, shares it, and keeps the chain the
cluster's authority signs and the authority itself in the files the
document names as `Certificate` and `TrustAnchor` — it names no
`PrivateKey` — presented from the next start, every handshake signed by the
keeper. The Android keeper is built and not yet run on a phone; the iOS one
is written and not built. The desktop has an Authority page besides, for a
role that may configure (ADR-0034, amendment 2026-10-22): the cluster's
authority kept in a folder on this machine — set up, inspected with every
certificate it signed, revoked from, its anchor and list exported, backed up
— and a node's request carried across an air gap signed, each act audited
and the runtime's (`AuthorityCertificate`). The phone has no native authority tools. Windows Desktop and Web share the
read-only cluster configuration view under Administration → Cluster configurations.
The Xmip logo at the top left offers Load… to add a named
`.xmip` file to this session's selector. Each cluster, including the last, has a
close × beside it; closing removes the local view without touching the file or
stopping its nodes. Closing the active cluster selects the next available one;
closing the last leaves an empty view that can load another file. Browser sessions
have independent selections. A newly loaded design has no live monitor connected
until a monitoring source is configured; loading does not invent operational readings.
The menu also has two direct commands for the selected cluster:
Open launches its source in the application associated with `.xmip`; Open with…
shows the operating system's application chooser. No editor is prescribed.
The file view separately offers Load cluster configuration… to select another
source for inspection; Desktop uses the native file picker and Web accepts an upload.
The runtime reads its cluster, nodes and
artifact groups. Node slices and invalid documents are refused in words.

Web offers a file download for the person's local associated application or
Open with chooser. A browser cannot directly launch the operating system's file handler.
These actions never save from Operations. A filesystem watcher reloads an open
source after external saves, including atomic file replacement. Reload is also
available manually. Browser uploads are copies and must be opened again after editing.
Configuration parsing remains the runtime's; the host only watches filesystem notices.

The host associates each monitored cluster with its complete source configuration.
A disconnected cluster retains the identity that source declares, without inventing
health readings. Opening a configuration does not start or deploy a cluster.
`ClusterFilesTest` checks read-only opening, editor handoff and external-save reload;
`ClusterListTest` checks source associations and disconnected cluster naming.
Native editing, validation, slicing and deployment contracts remain in Xmip.Surface
for the tools that own those operations; the Operations inline cluster editor is removed.
Configuration is each host's `gui.toml`, read by the runtime's one reader
through `xmip_operate.h` section 27 — so it names no runtime library, which
is `XMIP_RUNTIME_LIBRARY`, else the library beside the executable (ADR-0052,
amendment 2026-11-17) — with the same keys under
`[Xmip]`: `Surface = "local" | "snapshot" | "remote"`, `Local = <endpoint>`,
a node's local endpoint on this machine, when the surface is local — left
out, the page says no node is named — `Snapshot = <path>`
when the surface is a snapshot — a path with no file behind it is said so on
the page — `Address = <host:port>`, a node's operate address, when the surface
is remote, `Clusters`, one surface per cluster, each of its own kind —
`Clusters = [{ Surface = "local", Local = "xmip-<node>" }, { Surface =
"snapshot", Snapshot = <path> }]`, which wins over `Surface`, the one a
cluster local at the node that gathers its view (the design approved
2026-11-12, section 3.4) — `Role`, and, on the
desktop only, `ClusterConfiguration` (`cluster.xmip`, else
`xmip/cluster.xmip` under the app's data), `Node` (the node of it configured
here, planned only by Plan; none when unset) and `SliceDirectory` (where each node's slice is
written, else `xmip/slices` under the app's data). A remote surface follows a
node over gRPC to its operate listener, told when its publication advances
and never polling (ADR-0014, amendment 2026-10-12); the web host serves no
surface of its own to other machines, and its SignalR is only Blazor's
circuit to the browser. TOML,
because Xmip configures nothing in JSON anywhere — the web host's default
`appsettings.json` sources are removed in `Program.cs`, never watched for a
change (`hostBuilder:reloadConfigOnChange` off: each watch
took an inotify instance on Linux for a file never read), and the TOML reader
in `Xmip.Surface` takes their place.

## What the hosts audit

Both hosts audit through `xmip-core-audit` (ADR-0062), through
`Xmip.Surface`'s `ProgramAudit`, as programs `xmip-gui-web` and
`xmip-operations`, into the directory `[Xmip] AuditDirectory` names in
`gui.toml`, else the one `XMIP_AUDIT_DIRECTORY` names, else the
operating system's log. Each records its start and stop, every exception
nothing handled, and — through `Xmip.Gui`'s `AuditLoggerProvider`, added to
each host's logging — every error the host logs, with the exception, the
category and the event. A Blazor circuit that dies, which the browser shows
as *An unhandled error has occurred*, is logged by the framework at Error and
so is a record; the web host's `AuditCircuitHandler` records who was
connected — each circuit opened, its connection lost and regained, closed. The
desktop records each save of `cluster.xmip`, each node's slice and
its ship, every edit the runtime refused, and each validate and plan of a
node, with what the runtime answered. A web host that cannot start records why, and when the
runtime's library cannot be loaded at all the host writes one entry to the
operating system's log itself, saying so. A Debug build of the web host has
`/debug/unhandled`, which throws, so the path from a failure to its record
can be shown on the real host; a Release build has no such route.
`src/Xmip.Gui.Test`'s `AuditLoggerProviderTest` holds the circuit's case.

Monitor's Receive and Send cards complement item counts with logical payload totals
and rates in B/s, KB/s, MB/s and larger decimal units. Exact byte totals are in the
tooltip. These exclude framing and failed attempts; Receive counts an accepted
Stream once despite routing fan-out, and Send counts completed Messages. An older
node that publishes no byte counters says so explicitly. The first publication
has no rate; zero after an interval means no payload moved.

Monitor compares the same contributing scopes across successive publications for each
stage counter. A missing, returning or reset counter leaves that rate unavailable
until the next comparable sample. The retry queue shows the current number waiting,
including on the first publication.

Topology renders an external machine's published name with its associated
Parties beneath it on both sides of the cluster. Those names come from the
environment through the binding and runtime publication; Desktop and Web
share the rendering (ADR-0052, amendment 2026-12-15).

Storage nodes sit below the cluster frame. A ribbon inside the upper-right
corner shows A for Active or P for Passive. The tooltip names the full role.
Each active store has one smooth connection from the center of the lower frame
edge, even when idle. It uses the same style as other traffic. Only measured
client traffic pulses on the line. Writes move toward Storage and reads return
to the cluster. The tooltip and Details retain individual client measurements.
The line reflects the worst client fault. Replication stays separate and does
not mark a passive store active.
Moving flow shows direction, including reverse travel for a published response Message.
Connections leave a small gap at node boundaries.
Fixed request symbols and end arrows are omitted. Selecting a connection opens
its traffic details, including the published communication pattern. Replication stays subdued.
Clear corridors use smooth curves; routes around other nodes have rounded bends.
Node cards and the cluster frame have softer corners. The expandable legend explains only
the communication patterns present in the current drawing; no permanent exchange
key appears above it.
The external publisher currently supplies only SendReceive, so the response-Message
source path remains
unfinished (ADR-0052, amendment 2026-12-15; open problem 64).

Windows Desktop has a system-tray Monitor indicator: a full colored light with a
white Xmip mark and a tooltip naming the selected cluster and its worst recorded
condition. Healthy work is green, caution or missing readings yellow, exhaustion
or Holding orange, blocked or failed red. It updates on every page and while
visualization is off. Closing the window hides it and keeps monitoring; double-click
the tray icon or choose Show Xmip Operations to return. Exit Xmip Operations ends
the process and removes the tray entry. Taskbar and executable icons stay static.
NotifyIcon comes from the Windows Desktop framework; MAUI/WinUI remains the host.
The visualization toggle shares Me's dimensions, color and unboxed button style.
It appears only on views declaring visual movement (Monitor and Topology), including
while paused so movement can be started again. Other views hide it; the saved
preference continues to apply across navigation.
Topology's zoom, scale and Fit controls share the filter bar above the drawing;
Details opens from that same bar. Filtering and new publications keep the selected scale.
The topology frame and SVG bounds follow the visible nodes, retaining room for
the title, node pulses and outside connections. Hidden nodes leave no empty header
inside the Reference Environment. Fit initially shows the whole map and follows the available width and height.
Zoom adjusts this scale in ten percentage point steps. Native layout positions stay unchanged.
Dense configurations use multiple external columns; the canvas scales native
spacing in both dimensions and keeps small clusters compact. Rules depend on
configured geometry, not cluster names or a fixed set of cluster types.
MRE exercises 15 incoming and 20 outgoing machines;
SRE exercises one combined message server with separate storage. These are
configuration-only topology trials, with no synthetic traffic.
Published Send Port subscriptions also contribute conditional RX-to-TX links:
their filters appear in Details, and the path does not require a Work Process.
Each Subscription's pickup count measures its route where the destination is
bound to one node. Direct and processed paths use the same accent-colored
movement as a combined low latency node; unused paths stay quiet and solid.
Traffic gently pulses only the node box's border without expanding it or changing its interior.
Paused visualization and reduced motion keep borders steady.
Message-route labels show measured Journey rates, with the time unit calculated
by the shared runtime from milliseconds through years, including seconds. Hover
the rate for attributed payload throughput in B, KB, MB, GB, TB and larger units.
Missing measurements stay unavailable; storage operations are not Journey rates.

The selected cluster's configuration supplies its nodes and routes independently
of availability. Its live data updates health and traffic in place. Node, network
and Storage failures turn affected nodes and connections red without removing
routes. Loss of the monitoring connection keeps the configured map visible,
clearly marked disconnected, with live indicators hidden until updates resume.
Outage notices and Details retain the canvas geometry through health changes.
Storage access and replication follow the reported live primary after failover;
the file's order is a preference, not a permanent primary assignment. Standby
replication activity does not make a standby the client-serving primary.
Monitor retains the selected file's node and artifact inventory when live
publications are unavailable; health and throughput still come from observations.
Receive and Send lead with Streams per time unit, followed by Message and payload
throughput. Stage cards, node rows and drill-down figures display activity per
time unit, using the same automatic time units as Topology. Each rate selects
ms, s, min, h or d independently, then payload size scales for that period. Totals remain in
tooltips. Quantity names sit between number and denominator, such as
`70 streams/s`, `93 messages/s` and `2 journeys/ms`; payloads can show `1.5 KB/ms`.
Receive counts successfully published Messages; Send counts
successful transport Stream deliveries separately from completed Messages. An
unpublished quantity stays unavailable rather than being inferred from another.

Parties and Secrets offer Incoming identity, Outgoing identity and Both for
configuration and browsing. The shared Party administration edits central
identities through the runtime, retains secret references rather than secret
values, refuses save conflicts, and audits each save. Secrets derives its
direction filters from those associations; an unassociated secret stays visible
in All directions. Both Desktop and Web use this same component. It reads and
changes the selected cluster's own file, the one the host associates with that
cluster; where the host names none, it is refused in words. A save delivers
slices only where that file is the one this host delivers, and says so otherwise. Artifacts
refer to a Party and inherit the applicable identity (ADR-0019, amendment
2026-12-15). Forgiving Floating Predictive Design's VS Code guidance is recorded
in ADR-0064; its floating canvas remains scheduled there.
