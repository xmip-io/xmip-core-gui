namespace Xmip.Gui.Hosting;

/// <summary>Local references only. The Web host remembers basenames, never server paths.</summary>
public sealed record RecentFiles(Func<Task<string?>> Read, Func<string, Task> Write)
{
    /// <summary>The operator-local storage key.</summary>
    public const string Key = "xmip-recent-clusters";
}
