using AngleSharp.Dom;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Xmip.Gui.Components;
using Xmip.Surface;

namespace Xmip.Gui.Test;

public sealed class DependencyTreeTest : BunitContext
{
    private const string Root = "/reports?cluster=one&report=dependencies";

    [Fact]
    public void TheBrowserGetsNativeLinksAndSharedAndUnusedResources()
    {
        ReportComparison model = new("One",
            [new("Parent", null, [], [], "Evidence"), new("Child", "Parent", [], [], "Evidence")],
            [new("Work Processes", "A & B", ["Parent", "Child"], []),
             new("Work Processes", "Free", [], [])], ["Node"]);
        IRenderedComponent<DependencyTree> tree = Render<DependencyTree>(parameters => parameters
            .Add(p => p.Model, model)
            .Add(p => p.Address, new TreeAddress(Root, "resources", "Work Processes", "A & B"))
            .Add(p => p.Link, name => $"{Root}&row={name}"));
        IElement resources = tree.Find("section > details > details:nth-of-type(3)");
        Assert.True(resources.HasAttribute("open"));
        IHtmlCollection<IElement> links = resources.QuerySelectorAll(
            ":scope > details[open] > details[open] a");
        Assert.Equal($"{Root}&branch=resources&category=Work%20Processes&item=A%20%26%20B",
            links[0].GetAttribute("href"));
        Assert.Equal($"{Root}&row=Child", links[2].GetAttribute("href"));
        Assert.Equal(
            "Used by Parent, Child", resources.QuerySelector(".used")?.GetAttribute("title"));
        Assert.Equal("Unused", resources.QuerySelector(".unused")?.TextContent);
    }

    [Theory]
    [InlineData("requires", "Dependencies")]
    [InlineData("consumers", "Used by")]
    public void ADeepLinkOpensTheChildAndItsAncestors(string branch, string label)
    {
        ReportComparison model = new("One",
            [new("Parent", null, [], [], "Evidence"),
             new("Child & sibling", "Parent", [], [], "Evidence")], [], []);
        TreeAddress address = new(Root, branch, null, "Child & sibling");
        IRenderedComponent<DependencyTree> tree = Render<DependencyTree>(parameters => parameters
            .Add(p => p.Model, model)
            .Add(p => p.Address, address)
            .Add(p => p.Link, name => $"{Root}&row={Uri.EscapeDataString(name)}"));
        IElement link = tree.Find(
            "details[open] > details[open] > details[open] > details[open] > " +
            "details[open] > summary a");
        Assert.Equal(label, link.TextContent.Trim());
        Assert.Equal(
            $"{Root}&branch={branch}&item=Child%20%26%20sibling", link.GetAttribute("href"));
    }

    [Theory]
    [InlineData(0, false, false)]
    [InlineData(0, false, true)]
    [InlineData(0, true, false)]
    [InlineData(0, true, true)]
    [InlineData(1, false, false)]
    [InlineData(1, false, true)]
    [InlineData(1, true, false)]
    [InlineData(1, true, true)]
    public async Task DesktopFollowsTheLinkOnceWithItsModifiers(
        int clicks, bool control, bool shift)
    {
        WindowRecorder windows = new();
        Services.AddSingleton<IReportWindow>(windows);
        NavigationManager navigation = Services.GetRequiredService<NavigationManager>();
        string original = navigation.Uri;
        IRenderedComponent<TreeLink> link = Render<TreeLink>(parameters => parameters
            .Add(p => p.Href, Root)
            .AddChildContent("Open"));
        // The activation click has detail zero for Enter and one for the mouse.
        await link.Find("a").ClickAsync(new MouseEventArgs
        {
            Detail = clicks,
            CtrlKey = control,
            ShiftKey = shift,
        });
        if (control || shift)
        {
            Assert.Equal(Root, Assert.Single(windows.Opened));
            Assert.Equal(original, navigation.Uri);
        }
        else
        {
            Assert.Empty(windows.Opened);
            Assert.Equal(navigation.ToAbsoluteUri(Root).AbsoluteUri, navigation.Uri);
        }
    }

    private sealed class WindowRecorder : IReportWindow
    {
        public List<string> Opened { get; } = [];

        public void Open(string address) => Opened.Add(address);
    }
}
