using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Xmip.Gui.Components;

namespace Xmip.Gui.Test;

public sealed partial class TopNavTest
{
    private static readonly TestCluster s_fixture = TestCluster.Read();

    [Fact]
    public async Task LogoOffersFileActionsForTheSelectedClusterAndSharesMenuClosing()
    {
        NavigationManager navigation = Services.GetRequiredService<NavigationManager>();
        JSInterop.Mode = JSRuntimeMode.Loose;
        navigation.NavigateTo("/topology?cluster=My%20cluster");
        IRenderedComponent<TopNav> bar = Render<TopNav>();
        await bar.Find("[data-menu='xmip'] > button").ClickAsync();
        Assert.False(bar.Find("#navigation-xmip").HasAttribute("hidden"));
        Assert.Empty(bar.FindAll(".nav-submenu[data-menu='open-with']"));
        Assert.Equal(["Open…", "Close", "Save as…", "Undo", "Redo"],
            bar.FindAll("#navigation-xmip .nav-menu-link")
                .Select(link => link.TextContent.Trim()));
        await bar.Find("#navigation-xmip button").KeyDownAsync(
            new KeyboardEventArgs { Key = "Escape" });
        Assert.True(bar.Find("#navigation-xmip").HasAttribute("hidden"));
        await bar.Find("[data-menu='xmip'] > button").ClickAsync();
        await bar.Find("button.me-button").ClickAsync();
        Assert.True(bar.Find("#navigation-xmip").HasAttribute("hidden"));
    }

    [Fact]
    public async Task MovementToggleFollowsNavigationAndRemainsAvailableToResume()
    {
        NavigationManager navigation = Services.GetRequiredService<NavigationManager>();
        IRenderedComponent<TopNav> bar = Render<TopNav>();
        foreach (string address in new[] { "/monitor", $"/topology?cluster={s_fixture.Name}" })
        {
            await bar.InvokeAsync(() => navigation.NavigateTo(address));
            Assert.Single(bar.FindAll(".visualize-button"));
        }

        await bar.Find(".visualize-button").ClickAsync();
        Assert.Equal("false", bar.Find(".visualize-button").GetAttribute("aria-pressed"));
        foreach (string address in new[] { "/cluster-files", "/reports", "/parties", "/unknown" })
        {
            await bar.InvokeAsync(() => navigation.NavigateTo(address));
            Assert.Empty(bar.FindAll(".visualize-button"));
        }

        await bar.InvokeAsync(() => navigation.NavigateTo("/topology"));
        Assert.Equal("false", bar.Find(".visualize-button").GetAttribute("aria-pressed"));
        await bar.Find(".visualize-button").ClickAsync();
        Assert.Equal("true", bar.Find(".visualize-button").GetAttribute("aria-pressed"));
    }
}
