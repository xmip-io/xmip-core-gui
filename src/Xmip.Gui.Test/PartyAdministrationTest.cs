using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Xmip.Gui.Components;
using Xmip.Gui.Surface;
using Xmip.Surface;

namespace Xmip.Gui.Test;

public sealed class PartyAdministrationTest : BunitContext
{
    private static readonly TestCluster s_fixture = TestCluster.Read();

    private readonly TestFolder _place = new("gui-central-identities");

    private IRenderedComponent<PartyAdministration> At(Role role)
    {
        string path = _place.Inside("cluster.xmip");
        File.WriteAllText(path, $$"""
            [service]
            short_name = "Example"
            [nodes.{{s_fixture.Nodes[0]}}]
            roles = "receiving,work-processing,sending"
            [[parties]]
            name = "Incoming"
            id = "0199f3a2-5c4e-7b1d-9a3f-2e8c6d4b1a07"
            identities = [
                { mechanism = "mutual-tls", purpose = "receive", value = "CN=in", secret = "in" }
            ]
            [[parties]]
            name = "Outgoing"
            id = "0199f3a2-5c4e-7b1d-9a3f-2e8c6d4b1a08"
            identities = [
                { mechanism = "mutual-tls", purpose = "send", value = "CN=out", secret = "out" }
            ]
            [[parties]]
            name = "Shared"
            id = "0199f3a2-5c4e-7b1d-9a3f-2e8c6d4b1a09"
            identities = [
                { mechanism = "mutual-tls", purpose = "both", value = "CN=s", secret = "shared" }
            ]
            """);
        Services.AddSingleton(_ => new RoleContext(role, RoleAssignment.ProcessCaller()));
        Services.AddSingleton(new ProgramAudit("Xmip.Gui.Test", _place.Path));
        ReportHosting.Add(Services, new SliceDelivery(path, _place.Inside("slices"), null,
            _place.Inside("authority")));
        return Render<PartyAdministration>();
    }

    [Fact]
    public void ChoicesAndFiltersUseTheCentralDirectionModel()
    {
        IRenderedComponent<PartyAdministration> page = At(Role.Developer);
        Assert.Equal(["Incoming identity", "Outgoing identity", "Both"],
            page.FindAll(".identity-direction option").Select(option => option.TextContent));
        Assert.Equal(3, page.FindAll(".party-entry").Count);
        page.Find(".party-direction-filter").Change("both");
        Assert.Equal("Shared", page.Find(".party-entry h3").TextContent);
        page.Find(".party-entry button").Click();
        Assert.Equal("both", page.Find(".identity-direction").GetAttribute("value"));
        Assert.Equal("shared", page.Find(".identity-secret").GetAttribute("value"));
        page.Find(".party-direction-filter").Change("receive");
        Assert.Equal(["Incoming", "Shared"],
            page.FindAll(".party-entry h3").Select(heading => heading.TextContent));
    }

    [Fact]
    public void ObserverCannotConfigureCentralIdentities()
    {
        IRenderedComponent<PartyAdministration> page = At(Role.Observer);
        Assert.Empty(page.FindAll(".identity-save, .identity-secret, .party-entry"));
        Assert.Contains("configuration rights", page.Markup, StringComparison.Ordinal);
    }

    [Fact]
    public void BothAggregatesAssociationsWithoutInferringFromSecretNames()
    {
        PartyIdentityRecord[] identities =
        [new("api-key", "receive", "in", "same"), new("api-key", "send", "out", "same")];
        Assert.Equal(IdentityDirection.Both, IdentityDirection.Of(identities));
        Assert.Equal(string.Empty, IdentityDirection.Of([]));
        Assert.False(IdentityDirection.Matches("receive", string.Empty));
        Assert.True(IdentityDirection.Matches("receive", "both"));
        Assert.False(IdentityDirection.Matches("both", "send"));
    }

    protected override async ValueTask DisposeAsyncCore()
    {
        await base.DisposeAsyncCore();
        _place.Dispose();
    }
}
