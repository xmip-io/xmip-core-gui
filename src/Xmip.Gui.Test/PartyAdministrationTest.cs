using Bunit;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Xmip.Abi.Operate;
using Xmip.Gui.Components;
using Xmip.Gui.Surface;
using Xmip.Operate;
using Xmip.Surface;

namespace Xmip.Gui.Test;

public sealed class PartyAdministrationTest : BunitContext
{
    private static readonly TestCluster s_fixture = TestCluster.Read();

    // A cluster no file is delivered for.
    private static readonly TestCluster s_unfiled = TestCluster.ReadOther();

    private readonly TestFolder _place = new("gui-central-identities");

    private IRenderedComponent<PartyAdministration> At(Role role)
    {
        string path = _place.Inside("cluster.xmip");
        File.WriteAllText(path, $$"""
            [service]
            cluster_name = "{{s_fixture.Name}}"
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
        SignedIn(role);
        Host(path, [path]);
        return Render<PartyAdministration>(set => set.Add(
            page => page.Cluster, Services.GetRequiredService<ClusterSurfaces>().Clusters[0]));
    }

    // The person at the keyboard as `role`, who may save where it may.
    private void SignedIn(Role role)
    {
        IConfiguration settings = new ConfigurationBuilder().AddInMemoryCollection(
            new Dictionary<string, string?>
            {
                [RoleAssignment.ModeKey] = "Test",
                [RoleAssignment.DirectoryKey] = TesterDirectory.Kind,
                [RoleAssignment.ConfigurationKey] = role.ToString(),
            }).Build();
        Services.AddSingleton(_ =>
            RoleAssignment.From(settings).For(RoleAssignment.ProcessCaller()));
        Services.AddSingleton(new ProgramAudit("Xmip.Gui.Test", _place.Path));
    }

    // The host: a cluster for each of `files`, its own file or none, and the
    // one delivered here, `delivered`.
    private void Host(string delivered, string[] files)
    {
        // The container owns the set, and the set its operators.
#pragma warning disable CA2000 // ClusterSurfaces disposes the operators it is given.
        Services.AddSingleton(_ => ClusterSurfaces
            .Over(files.Select((file, at) => new ScriptedSurface
            {
                Conditions = file.Length > 0 ? [] :
                [
                    new HealthRecord($"{s_unfiled.Scope}/node/{at}", HealthState.Fine, 0,
                        string.Empty, DateTimeOffset.UnixEpoch),
                ],
            }))
            .WithConfigurationFiles(files, _place.Path));
#pragma warning restore CA2000
        ReportHosting.Add(Services, new SliceDelivery(delivered, _place.Inside("slices"), null,
            _place.Inside("authority")));
    }

    private string Written(string name)
    {
        string path = _place.Inside($"{name}.xmip");
        File.WriteAllText(path, $$"""
            [service]
            cluster_name = "{{name}}"
            short_name = "{{name}}"
            [nodes.{{s_fixture.Nodes[0]}}]
            roles = "receiving,work-processing,sending"
            [[parties]]
            name = "Party of {{name}}"
            id = "0199f3a2-5c4e-7b1d-9a3f-2e8c6d4b1a07"
            identities = [
                { mechanism = "mutual-tls", purpose = "receive", value = "CN=in", secret = "in" }
            ]
            """);
        return path;
    }

    [Fact]
    public void EachClusterIsReadAndChangedInItsOwnFileAndNeverInTheHostsDefault()
    {
        string first = Written("First");
        string second = Written("Second");
        string untouched = File.ReadAllText(first);
        Host(first, [first, second, string.Empty]);
        SignedIn(Role.Developer);
        IRenderedComponent<PartyAdministration> page = Render<PartyAdministration>(
            set => set.Add(at => at.Cluster, "First"));
        Assert.Equal("Party of First", page.Find(".party-entry h3").TextContent);

        page.Render(set => set.Add(at => at.Cluster, "Second"));
        Assert.Equal("Party of Second", page.Find(".party-entry h3").TextContent);
        page.Find(".party-entry button").Click();
        page.Find(".identity-value").Change("CN=changed");
        page.Find(".identity-save").Click();
        Assert.Contains("delivers no slices of Second",
            page.Find(".identity-status").TextContent, StringComparison.Ordinal);
        Assert.Contains("CN=changed", File.ReadAllText(second), StringComparison.Ordinal);
        Assert.Equal(untouched, File.ReadAllText(first));

        page.Render(set => set.Add(at => at.Cluster, s_unfiled.Name));
        Assert.Empty(page.FindAll(".party-entry, .identity-save"));
        Assert.Contains($"REFUSED: this host names no configuration file for {s_unfiled.Name}",
            page.Markup, StringComparison.Ordinal);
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
    public void IncomingCanBecomeBothInPlaceWithoutReenteringTheSecret()
    {
        IRenderedComponent<PartyAdministration> page = At(Role.Developer);
        page.Find(".party-entry button").Click();
        page.Find(".identity-direction").Change("both");
        Assert.Equal("Incoming", page.Find(".identity-party").GetAttribute("value"));
        Assert.Equal("mutual-tls", page.Find(".identity-mechanism").GetAttribute("value"));
        Assert.Equal("CN=in", page.Find(".identity-value").GetAttribute("value"));
        Assert.Equal("in", page.Find(".identity-secret").GetAttribute("value"));
        Assert.Contains("same Secret, in", page.Find(".identity-guidance").TextContent,
            StringComparison.Ordinal);

        page.Find(".identity-save").Click();
        ClusterConfiguration saved = ClusterConfiguration.Open(_place.Inside("cluster.xmip"));
        ArtifactEntry party = saved.Views.Of("party")!.Entries[0];
        PartyIdentityRecord identity = Assert.Single(party.Identities);
        Assert.Equal(new PartyIdentityRecord("mutual-tls", "both", "CN=in", "in"), identity);
    }

    [Fact]
    public void BothNeedsASecretButSwitchingBackKeepsAnIncomingMatcher()
    {
        IRenderedComponent<PartyAdministration> page = At(Role.Developer);
        page.Find(".party-entry button").Click();
        page.Find(".identity-secret").Change("");
        page.Find(".identity-direction").Change("both");
        Assert.True(page.Find(".identity-save").HasAttribute("disabled"));
        Assert.Contains("Choose a Secret", page.Find(".identity-guidance").TextContent,
            StringComparison.Ordinal);
        page.Find(".identity-direction").Change("receive");
        Assert.False(page.Find(".identity-save").HasAttribute("disabled"));
        Assert.Equal("CN=in", page.Find(".identity-value").GetAttribute("value"));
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
