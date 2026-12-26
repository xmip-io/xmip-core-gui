using System.Globalization;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.Extensions.DependencyInjection;
using Xmip.Gui.Pages;
using Xmip.Gui.Surface;
using Xmip.Surface;

namespace Xmip.Gui.Test;

/// <summary>
/// The Secrets view (ADR-0014, amendment 2026-10-30; ADR-0019, amendment
/// 2026-10-29), over a surface the test composes: the secrets a node keeps by
/// name, kind, when — where the person is, the UTC in the title — and by
/// whom, and never a value; a secret set from a password field and from a
/// chosen file, through the one gate, audited by its name and never its value,
/// and the value held by nothing on the page once handed on; an Observer told
/// the listing is an Operator's and shown neither it nor the act; and a
/// surface that reaches no node said in words.
/// </summary>
public sealed class SecretsViewTest : BunitContext
{
    private const string Value = "a-value-never-shown-4711";

    private static readonly DateTimeOffset s_then = new(2026, 10, 30, 12, 5, 0, TimeSpan.Zero);

    // The caller the runtime proved, this process's account: who sets.
    private static readonly string s_tester = RoleAssignment.ProcessCaller()?.Name ?? "nobody";

    private readonly TestFolder _place = new("gui-secrets");

    private readonly ScriptedSurface _surface = new()
    {
        Kept = [new SecretRecord("partner-x-sftp", "key", s_then, "CN=operator")],
    };

    public SecretsViewTest()
    {
        Services.AddSingleton(ClusterSurfaces.Over(_surface));
        Services.AddSingleton(new ProgramAudit("Xmip.Gui.Test", _place.Path));
    }

    /// <inheritdoc />
    protected override async ValueTask DisposeAsyncCore()
    {
        await base.DisposeAsyncCore();
        _place.Dispose();
    }

    private string Audit => File.ReadAllText(_place.Inside("audit.toml"));

    private IRenderedComponent<Secrets> At(string address, Role role)
    {
        Services.AddSingleton(_ => new RoleContext(role, RoleAssignment.ProcessCaller()));
        Services.GetRequiredService<NavigationManager>().NavigateTo(address);
        return Render<Secrets>();
    }

    private static string[] Column(IRenderedComponent<Secrets> page, string column)
    {
        return
        [
            .. page.FindAll($".secret-records div.subs-row:not(.subs-head) .secret-{column}")
                .Select(cell => cell.TextContent.Trim()),
        ];
    }

    [Fact]
    public void DirectionFollowsTheSelectedPartyEvenWhenTwoPartiesUseTheSameSecret()
    {
        string path = _place.Inside("cluster.xmip");
        File.WriteAllText(path, $$"""
            [service]
            short_name = "Example"
            [nodes.{{TestCluster.Read().Nodes[0]}}]
            roles = "receiving,work-processing,sending"
            [[parties]]
            name = "Supplier"
            id = "0199f3a2-5c4e-7b1d-9a3f-2e8c6d4b1a07"
            identities = [
                { mechanism = "api-key", purpose = "receive", value = "in", secret = "key" },
                { mechanism = "api-key", purpose = "both", value = "shared", secret = "both" }
            ]
            [[parties]]
            name = "Buyer"
            id = "0199f3a2-5c4e-7b1d-9a3f-2e8c6d4b1a08"
            identities = [
                { mechanism = "api-key", purpose = "send", value = "out", secret = "key" }
            ]
            """);
        Services.AddSingleton(ClusterSurfaces.Over(_surface)
            .WithConfigurationFiles([path], _place.Path));
        ReportHosting.Add(Services, new SliceDelivery(path, _place.Inside("slices"), null,
            _place.Inside("authority")));
        _surface.Kept =
        [
            new SecretRecord("key", "password", s_then, "operator"),
            new SecretRecord("both", "password", s_then, "operator"),
            new SecretRecord("unused", "password", s_then, "operator"),
        ];
        IRenderedComponent<Secrets> page = At("/secrets", Role.Developer);
        page.Find(".secret-party-filter").Change("Supplier");
        Assert.Equal(["Incoming identity", "Both"], Column(page, "use"));
        page.Find(".secret-direction-filter").Change("send");
        Assert.Equal(["both"], Column(page, "name"));
        page.Find(".secret-party-filter").Change("Buyer");
        Assert.Equal(["Outgoing identity"], Column(page, "use"));
        page.Find(".secret-direction-filter").Change("both");
        Assert.Empty(Column(page, "name"));
        page.Find(".secret-party-filter").Change("");
        page.Find(".secret-direction-filter").Change("");
        Assert.Equal(["key", "both", "unused"], Column(page, "name"));
    }

    [Fact]
    public void EachSecretIsListedByNameKindWhenAndWhoAndNeverByValue()
    {
        IRenderedComponent<Secrets> page = At("/secrets", Role.Operator);

        Assert.Equal(["partner-x-sftp"], Column(page, "name"));
        Assert.Equal(["key"], Column(page, "kind"));
        Assert.Equal(["CN=operator"], Column(page, "by"));
        Assert.Equal([PersonTime.Said(s_then)], Column(page, "at"));
        Assert.Equal("2026-10-30 12:05:00Z", page.Find(".secret-at").GetAttribute("title"));
        Assert.Equal(
            ["name", "kind", "identity direction", "set", "set by"],
            page.FindAll(".secret-records .subs-head span").Select(head => head.TextContent));
        Assert.Equal([string.Empty], _surface.Listings);
        Assert.Equal(Secrets.Named, page.Find(".subs-configured").TextContent);
    }

    [Fact]
    public void ATimeIsSaidWhereThePersonIsWithItsOffset()
    {
        TimeZoneInfo east = TimeZoneInfo.CreateCustomTimeZone(
            "east", TimeSpan.FromHours(2), "east", "east");

        Assert.Equal(
            "10/30/2026 14:05:00 UTC+02:00",
            PersonTime.Said(s_then, east, CultureInfo.InvariantCulture));
        Assert.Equal(
            "10/30/2026 12:05:00 UTC",
            PersonTime.Said(s_then, TimeZoneInfo.Utc, CultureInfo.InvariantCulture));
    }

    [Fact]
    public void AnAdministratorSetsOneFromThePasswordFieldAndNothingKeepsTheValue()
    {
        IRenderedComponent<Secrets> page = At("/secrets", Role.Administrator);

        Assert.True(page.Find(".secret-set button").HasAttribute("disabled"));
        page.Find("input.secret-set-name").Input("partner-x-https");
        page.Find("select.secret-set-kind").Change("password");
        Assert.Equal("password", page.Find("input.secret-set-value").GetAttribute("type"));
        page.Find("input.secret-set-value").Input(Value);
        page.Find(".secret-set button").Click();

        Assert.Equal([$" partner-x-https password {Value} {s_tester}"], _surface.SecretsSet);
        Assert.Equal(["partner-x-https", "partner-x-sftp"], Column(page, "name").Order());
        Assert.Contains(
            "the secret 'partner-x-https', a password, is set",
            page.Find(".subs-said").TextContent,
            StringComparison.Ordinal);

        // Never echoed, never kept: the field is empty again and the value is
        // nowhere on the page or in the audit, which names the secret.
        Assert.DoesNotContain(Value, page.Markup, StringComparison.Ordinal);
        Assert.True(
            string.IsNullOrEmpty(page.Find("input.secret-set-value").GetAttribute("value")));
        Assert.Equal("partner-x-https", page.Find("input.secret-set-name").GetAttribute("value"));
        Assert.Contains("action = \"secret.set\"", Audit, StringComparison.Ordinal);
        Assert.Contains("\"secret\" = \"partner-x-https\"", Audit, StringComparison.Ordinal);
        Assert.DoesNotContain(Value, Audit, StringComparison.Ordinal);
    }

    [Fact]
    public void AValueIsReadFromAChosenFile()
    {
        const string Pem = "-----BEGIN OPENSSH PRIVATE KEY-----\nAAAA\n"
            + "-----END OPENSSH PRIVATE KEY-----\n";
        IRenderedComponent<Secrets> page = At("/secrets", Role.Administrator);

        page.Find("input.secret-set-name").Input("partner-x-sftp");
        page.Find("select.secret-set-from").Change("file");
        Assert.Empty(page.FindAll("input.secret-set-value"));
        page.FindComponent<InputFile>().UploadFiles(
            InputFileContent.CreateFromText(Pem, "partner-x.key"));
        page.Find(".secret-set button").Click();

        Assert.Equal([$" partner-x-sftp password {Pem} {s_tester}"], _surface.SecretsSet);
        Assert.DoesNotContain("BEGIN OPENSSH", page.Markup, StringComparison.Ordinal);
        Assert.DoesNotContain("BEGIN OPENSSH", Audit, StringComparison.Ordinal);
        Assert.True(page.Find(".secret-set button").HasAttribute("disabled"));
    }

    [Theory]
    [InlineData(Role.Observer)]
    [InlineData(Role.Operator)]
    [InlineData(Role.Developer)]
    public void NonAdministratorsSeeMetadataOnly(Role role)
    {
        IRenderedComponent<Secrets> page = At("/secrets", role);
        Assert.NotEmpty(_surface.Listings);
        Assert.Empty(page.FindAll(".secret-set"));
    }

    [Fact]
    public void ASurfaceThatReachesNoNodeSaysSoInWords()
    {
        _surface.Kept = null;

        IRenderedComponent<Secrets> page = At("/secrets", Role.Administrator);

        Assert.Equal(
            "REFUSED: scripted reaches no node, so lists no secrets",
            page.Find(".subs-said.refused").TextContent.Trim());
        // Refused is not empty: nothing claims the node keeps none.
        Assert.Empty(page.FindAll(".secret-records"));
    }

    [Fact]
    public void TheNodeInTheAddressIsTheOneAskedAndATickAsksNothingAgain()
    {
        TestCluster names = TestCluster.Read();
        string node = $"{names.Scope}/node/{names.WithRole("sending")}";
        IRenderedComponent<Secrets> page =
            At($"/secrets?location={Uri.EscapeDataString(node)}", Role.Administrator);

        page.Render();

        Assert.Equal([node], _surface.Listings);
        Assert.Equal($"/secrets?location={Uri.EscapeDataString(node)}", ScopeLink.Secrets(node));
        Assert.Equal("/secrets", ScopeLink.Secrets(names.Scope));
    }

    [Theory]
    [InlineData("password", "login")]
    [InlineData("key", "ssh")]
    [InlineData("certificate", "tls")]
    public void ASecretCategoryFiltersTheListAndSelectsItsSetKind(string kind, string name)
    {
        _surface.Kept =
        [
            new("login", "password", s_then, "CN=operator"),
            new("ssh", "key", s_then, "CN=operator"),
            new("tls", "certificate", s_then, "CN=operator"),
        ];
        IRenderedComponent<Secrets> page = At($"/secrets?kind={kind}", Role.Administrator);

        Assert.Equal([name], Column(page, "name"));
        Assert.Equal([kind], Column(page, "kind"));
        Assert.Equal(kind, page.Find("select.secret-set-kind").GetAttribute("value"));
        Assert.True(page.Find("select.secret-set-kind").HasAttribute("disabled"));
        Assert.Contains("Party's identity", page.Find(".subs-configured").TextContent,
            StringComparison.Ordinal);
    }

    [Fact]
    public void ChangingCategoryReusesMetadataAndClearsTheUnsubmittedValue()
    {
        IRenderedComponent<Secrets> page = At("/secrets?kind=password", Role.Administrator);
        page.Find("input.secret-set-value").Input(Value);

        Services.GetRequiredService<NavigationManager>().NavigateTo("/secrets?kind=key");

        page.WaitForAssertion(() =>
            Assert.Equal("key", page.Find("select.secret-set-kind").GetAttribute("value")));
        Assert.Equal(["partner-x-sftp"], Column(page, "name"));
        Assert.Equal(string.Empty, page.Find("input.secret-set-value").GetAttribute("value"));
        Assert.Single(_surface.Listings);
    }

    [Fact]
    public void AnUnknownSecretKindIsRefusedBeforeTheNodeIsAsked()
    {
        IRenderedComponent<Secrets> page = At("/secrets?kind=unknown", Role.Administrator);

        Assert.Contains("no secret kind", page.Find(".subs-said.refused").TextContent,
            StringComparison.Ordinal);
        Assert.Empty(page.FindAll(".secret-records, .secret-set"));
        Assert.Empty(_surface.Listings);
    }
}
