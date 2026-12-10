using System.Diagnostics.CodeAnalysis;
using Xmip.Operate;

namespace Xmip.Gui.Surface;

/// <summary>How a host reads the runtime's section 25 for the Reports view
/// (<see cref="ReportHosting"/>): true with it, or false with why in the
/// runtime's words — an answer, never a throw.</summary>
/// <param name="reports">The section, where the runtime has it.</param>
/// <param name="refusal">Why it has none.</param>
public delegate bool ReportsReader(
    [NotNullWhen(true)] out RuntimeReports? reports, [NotNullWhen(false)] out string? refusal);
