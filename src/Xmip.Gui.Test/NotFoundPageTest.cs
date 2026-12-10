using System.Net;
using AngleSharp.Dom;
using AngleSharp.Html.Parser;
using Microsoft.AspNetCore.Mvc.Testing;
using Xmip.Surface;

namespace Xmip.Gui.Test;

/// <summary>
/// An address nothing serves is answered 404 with the one not-found page
/// both hosts share (Xmip.Gui's NotFound), drawn inside the host's own
/// layout: the web host asks the page's address again for the answer, and
/// its router draws the page through its RouteView, with its layout.
/// </summary>
public sealed class NotFoundPageTest : IDisposable
{
    // Made here; the audit beneath it is the host's to make.
    private readonly TestFolder _folder = new("gui-not-found");

    [Fact]
    public async Task AnAddressNothingServesIsAnsweredWithTheSharedPageInTheWebHostsLayout()
    {
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        // The factory disposes the one it derives.
        await using WebApplicationFactory<Program> factory = new();
        await using WebApplicationFactory<Program> host = factory
            .WithWebHostBuilder(builder => builder
                .UseSetting(ProcessDeclaration.PurposeKey, "test")
                .UseSetting(ProgramAudit.ConfigurationKey, _folder.Inside("audit")));
        using HttpClient browser = host.CreateClient();

        using HttpResponseMessage answer = await browser.GetAsync(
            new Uri("nothing-serves-this", UriKind.Relative), cancellationToken);
        string page = await answer.Content.ReadAsStringAsync(cancellationToken);
        using IDocument document =
            await new HtmlParser().ParseDocumentAsync(page, cancellationToken);

        Assert.Equal(HttpStatusCode.NotFound, answer.StatusCode);
        Assert.Equal(
            "Nothing is here.", document.QuerySelector("section.trouble h1")?.TextContent);
        // The web host's layout, around the page: its error line is its own.
        Assert.NotNull(document.QuerySelector("#blazor-error-ui"));
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _folder.Dispose();
    }
}
