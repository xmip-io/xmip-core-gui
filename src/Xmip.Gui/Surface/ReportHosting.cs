using System.Diagnostics.CodeAnalysis;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Xmip.Operate;
using Xmip.Surface;

namespace Xmip.Gui.Surface;

/// <summary>
/// The runtime's Report reader and optional host delivery defaults. Every
/// opening uses the selected cluster's explicitly associated file; the host's
/// default node applies only when that same file is selected. The desktop
/// registers through <see cref="Add"/>, the web through <see cref="Named"/>.
/// A host registering none still reads the loaded runtime (<see cref="Loaded"/>).
/// A runtime without Reports refuses explicitly.
/// </summary>
/// <param name="reports">The runtime's section 25, or why there is none:
/// asked each time the view reads, so a refusal is the view's to say, never
/// the host's to crash on.</param>
/// <param name="probed">The optional host delivery default; never a fallback
/// for a selected cluster without an associated file.</param>
public sealed class ReportHosting(ReportsReader reports, SliceDelivery? probed)
{
    /// <summary>The runtime this process loaded, and no host delivery default: how
    /// a host that registers nothing hosts the view.</summary>
    public static ReportHosting Loaded { get; } = new(Loads, null);

    /// <summary>The runtime's section 25; false, with why in its words, where
    /// the runtime is not loaded or is a remote build, which has none.</summary>
    public bool TryReports(
        [NotNullWhen(true)] out RuntimeReports? read, [NotNullWhen(false)] out string? refusal)
    {
        return reports(out read, out refusal);
    }

    /// <summary>The host's default delivery. A selected cluster's associated
    /// source file takes precedence; its default node is used only for this file.</summary>
    public SliceDelivery? Probed { get; } = probed;

    /// <summary>Host the Reports view on <paramref name="services"/> as the
    /// desktop does: the runtime this process loaded, the Reports opening on
    /// the <c>cluster.xmip</c> <paramref name="delivery"/> delivers, on the
    /// node configured there unless the address names another.</summary>
    public static IServiceCollection Add(IServiceCollection services, SliceDelivery delivery)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(delivery);

        return services.AddSingleton(new ReportHosting(Loads, delivery));
    }

    // The section 25 of the runtime this process loaded, or why there is
    // none: no runtime loaded, or a build without it.
    private static bool Loads(
        [NotNullWhen(true)] out RuntimeReports? read, [NotNullWhen(false)] out string? refusal)
    {
        if (!RuntimeLibrary.TryGetRules(out RuntimeRules? rules, out refusal))
        {
            read = null;
            return false;
        }

        read = rules.Reports;
        refusal = read is null ? rules.Refusal(RuntimeReports.Entrypoints) : null;

        return read is not null;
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
