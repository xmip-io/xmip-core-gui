using AngleSharp.Dom;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Xmip.Gui.Components;

namespace Xmip.Gui.Test;

// Nested Secrets navigation shares the same TopNav test context and fixtures.
public sealed partial class TopNavTest
{
    [Theory]
    [InlineData("/secrets?kind=key&location=node", "/secrets?kind=key")]
    [InlineData("/secrets?location=node", "/secrets")]
    [InlineData("/parties", "/parties")]
    public void TheSelectedCategoryAloneIsMarkedAsTheCurrentDestination(string address, string href)
    {
        Services.GetRequiredService<NavigationManager>().NavigateTo(address);
        IRenderedComponent<TopNav> bar = Render<TopNav>(parameters => parameters
            .Add(nav => nav.Links, s_configure));

        Assert.Equal([href], bar.FindAll(".nav-menu-link.active")
            .Select(link => link.GetAttribute("href")));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void SecretsGroupsPasswordsAndTheCertificatesAvailableInTheHost(bool certificates)
    {
        IRenderedComponent<TopNav> bar = Render<TopNav>(parameters => parameters
            .Add(nav => nav.Links, certificates ? ["certificate"] : []));
        bar.Find("[data-menu='administration'] > button").Click();

        Assert.Empty(bar.FindAll("#navigation-administration > a[href='/certificates']"));
        Assert.True(bar.Find("#navigation-secrets").HasAttribute("hidden"));
        IElement toggle = bar.Find("[data-menu='secrets'] > button");
        Assert.Contains("passwords", toggle.GetAttribute("title"), StringComparison.Ordinal);
        Assert.Equal("navigation-secrets", toggle.GetAttribute("aria-controls"));
        toggle.Click();

        Assert.False(bar.Find("#navigation-administration").HasAttribute("hidden"));
        Assert.False(bar.Find("#navigation-secrets").HasAttribute("hidden"));
        string[] hrefs = certificates
            ? ["/secrets", "/secrets?kind=password", "/secrets?kind=key",
                "/secrets?kind=certificate", "/certificates"]
            : ["/secrets", "/secrets?kind=password", "/secrets?kind=key",
                "/secrets?kind=certificate"];
        Assert.Equal(hrefs,
            bar.FindAll("#navigation-secrets a").Select(link => link.GetAttribute("href")));
        Assert.Equal("All secrets",
            bar.Find("#navigation-secrets a[href='/secrets']").TextContent.Trim());

        bar.Find("#navigation-secrets a").Click();
        Assert.True(bar.Find("#navigation-administration").HasAttribute("hidden"));
        Assert.True(bar.Find("#navigation-secrets").HasAttribute("hidden"));
        bar.Find("[data-menu='administration'] > button").Click();
        Assert.True(bar.Find("#navigation-secrets").HasAttribute("hidden"));
    }

    [Fact]
    public async Task EscapeClosesSecretsBeforeAdministrationAndReturnsFocus()
    {
        IRenderedComponent<TopNav> bar = Render<TopNav>();
        string? reference = bar.Find("[data-menu='secrets'] > button").GetAttribute(Reference);
        Assert.False(string.IsNullOrEmpty(reference), "the Secrets button is referenced");
        await bar.Find("[data-menu='administration'] > button").ClickAsync();
        await bar.Find("[data-menu='secrets'] > button").ClickAsync();

        await bar.Find("#navigation-secrets a").KeyDownAsync(
            new KeyboardEventArgs { Key = "Escape" });

        Assert.True(bar.Find("#navigation-secrets").HasAttribute("hidden"));
        Assert.False(bar.Find("#navigation-administration").HasAttribute("hidden"));
        ElementReference focused =
            (ElementReference)JSInterop.VerifyFocusAsyncInvoke().Arguments[0]!;
        Assert.Equal(reference, focused.Id);

        await bar.Find("[data-menu='secrets'] > button").KeyDownAsync(
            new KeyboardEventArgs { Key = "Escape" });
        Assert.True(bar.Find("#navigation-administration").HasAttribute("hidden"));
    }

}
