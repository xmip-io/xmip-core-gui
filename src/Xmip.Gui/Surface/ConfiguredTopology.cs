using Xmip.Operate;
using Xmip.Surface;

namespace Xmip.Gui.Surface;

/// <summary>The selected file owns the map; node publications only decorate that map.</summary>
public sealed class ConfiguredTopology
{
    private string _file = string.Empty;
    private DateTime _saved;
    private TopologySnapshot? _configured;
    private string _standing = string.Empty;

    /// <summary>Whether live monitoring is currently unavailable.</summary>
    public bool IsStale { get; private set; }

    /// <summary>The selected test publisher explicitly ended its run.</summary>
    public bool TestEnded { get; private set; }

    /// <summary>Why a configuration could not be loaded or reloaded.</summary>
    public string Refusal { get; private set; } = string.Empty;

    /// <summary>The selected file's artifact inventory, independent of node availability.</summary>
    public ConfigurationViews? Views { get; private set; }

    /// <summary>Read configured routes, then apply observations without removing routes.</summary>
    public TopologySnapshot Read(string file, IOperatorSurface publisher, TopologySnapshot observed)
    {
        ArgumentNullException.ThrowIfNull(file);
        ArgumentNullException.ThrowIfNull(publisher);
        ArgumentNullException.ThrowIfNull(observed);
        if (!string.Equals(file, _file, StringComparison.Ordinal))
        {
            _file = file;
            _saved = default;
            _configured = null;
            Views = null;
            _standing = string.Empty;
            Refusal = string.Empty;
        }

        ScopeIndex? index = publisher.IsAvailable ? publisher.Index() : null;
        TestEnded = index?.Own($"{publisher.Root()}/test/ended") is not null;
        bool available = index is not null && !TestEnded;
        IsStale = !available;
        if (file.Length == 0)
        {
            return TestEnded ? TopologyObservations.Ended(observed) : observed;
        }

        DateTime saved = File.GetLastWriteTimeUtc(file);
        string standing = string.Join('\n', observed.Nodes.Where(node => node.Standing.Length > 0)
            .Select(node => $"{node.Id}={node.Standing}"));
        if (_configured is null || saved != _saved || (available && standing != _standing))
        {
            _saved = saved;
            _standing = standing;
            Load(file, available ? publisher.Published() : string.Empty);
        }

        return TestEnded
            ? TopologyObservations.Ended(_configured ?? observed)
            : _configured is { } configured
                ? TopologyObservations.Over(configured, observed, available, index) : observed;
    }

    private void Load(string file, string observed)
    {
        try
        {
            if (!RuntimeLibrary.TryGetSection(static rules => rules.Design,
                RuntimeDesign.Entrypoints, out RuntimeDesign? design, out string? missing))
            {
                Refusal = missing;
                return;
            }

            string text = File.ReadAllText(file);
            if (!design.TryTopology(text, file,
                out string? publication, out string? refusal, observed))
            {
                Refusal = refusal;
                return;
            }

            if (!RuntimeLibrary.Rules.Publications.TryRead(publication,
                out Publication? read, out string? unread))
            {
                Refusal = unread;
                return;
            }

            _configured = read.Topology;
            Views = ConfigurationViews.TryRead(design, text,
                out ConfigurationViews views, out _) ? views : null;
            Refusal = string.Empty;
        }
        catch (Exception problem) when (problem is IOException or UnauthorizedAccessException)
        {
            Refusal = problem.Message;
        }
    }
}
