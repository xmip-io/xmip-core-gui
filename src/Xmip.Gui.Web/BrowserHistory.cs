using Microsoft.JSInterop;
using Xmip.Gui.Hosting;

namespace Xmip.Gui.Web;

/// <summary>Remember basenames in this browser only. Private mode may deny storage.</summary>
internal sealed class BrowserHistory(IJSRuntime browser)
{
    internal async Task<string?> ReadAsync()
    {
        try
        {
            return await browser.InvokeAsync<string?>("localStorage.getItem", RecentFiles.Key);
        }
        catch (JSException)
        {
            return null;
        }
    }

    internal async Task WriteAsync(string names)
    {
        try
        {
            await browser.InvokeVoidAsync("localStorage.setItem", RecentFiles.Key, names);
        }
        catch (JSException)
        {
            // The session remains usable when the browser refuses persistence.
        }
    }
}
