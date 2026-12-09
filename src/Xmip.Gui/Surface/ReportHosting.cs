using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Xmip.Operate;
using Xmip.Surface;

namespace Xmip.Gui.Surface;

/// <summary>
/// What the Reports view is hosted with (ADR-0072, amendments 2026-11-10
/// and 2026-12-09): the runtime's section 25 it reads every Report through,
/// and, on a host that names a cluster's <c>cluster.xmip</c>, the file its
/// Reports open on. One place for both, so the desktop registers the view
/// through <see cref="Add"/>, the web through <see cref="Named"/>, and a
/// test hosts it the same way. A host that registers none — a web host
/// whose <c>gui.toml</c> names no cluster's file — reads the runtime this
/// process loaded and opens nothing (<see cref="Loaded"/>); on the phone, a
/// remote build, reading the runtime refuses in its words, and the view says
/// so.
/// </summary>
/// <param name="reports">The runtime's section 25: asked each time the view
/// reads, so a refusal is the view's to say, never the host's to crash
/// on.</param>
/// <param name="probed">The cluster's file the Reports open on, with the
/// node configured here; null on a host that names none.</param>
public sealed class ReportHosting(Func<RuntimeReports> reports, SliceDelivery? probed)
{
    /// <summary>The runtime this process loaded, and no cluster's file: how
    /// a host that registers nothing hosts the view.</summary>
    public static ReportHosting Loaded { get; } =
        new(() => RuntimeLibrary.Rules.Reports, null);

    /// <summary>The runtime's section 25.</summary>
    /// <exception cref="InvalidOperationException">The runtime is not loaded,
    /// or is a remote build: in its words.</exception>
    public RuntimeReports Reports => reports();

    /// <summary>The cluster's file the Reports open on; null where this host
    /// names none.</summary>
    public SliceDelivery? Probed { get; } = probed;

    /// <summary>Host the Reports view on <paramref name="services"/> as the
    /// desktop does: the runtime this process loaded, the Reports opening on
    /// the <c>cluster.xmip</c> <paramref name="delivery"/> delivers, on the
    /// node configured there unless the address names another.</summary>
    public static IServiceCollection Add(IServiceCollection services, SliceDelivery delivery)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(delivery);

        return services.AddSingleton(
            new ReportHosting(() => RuntimeLibrary.Rules.Reports, delivery));
    }

    /// <summary>Host the Reports view on <paramref name="services"/> as the
    /// web does: on the <c>cluster.xmip</c> <paramref name="configuration"/>
    /// names (<see cref="SliceDelivery.ClusterKey"/>), resolved against
    /// <paramref name="basePath"/>, on the node it names
    /// (<see cref="SliceDelivery.NodeKey"/>) unless the address names
    /// another. Where it names none, nothing is registered: the view lists
    /// every Report and says where one opens.</summary>
    public static IServiceCollection Named(
        IServiceCollection services, IConfiguration configuration, string basePath)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        return string.IsNullOrWhiteSpace(configuration[SliceDelivery.ClusterKey])
            ? services
            : Add(services, SliceDelivery.From(configuration, basePath, basePath));
    }
}
