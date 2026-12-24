namespace Xmip.Gui.Hosting;

/// <summary>Native selection, associated application and application chooser.</summary>
public sealed record ClusterFileTools(
    Func<Task<string?>> Pick, Func<string, Task<bool>> Open,
    Func<string, Task<bool>>? OpenWith = null,
    Func<string, string, Task>? SaveAs = null);
