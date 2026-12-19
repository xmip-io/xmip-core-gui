using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Xmip.Operations.Components.Pages;

namespace Xmip.Operations.Test;

/// <summary>Certificate types stay together without exposing authority
/// tools to observers.</summary>
public sealed class CertificateNavigationTest : BunitContext
{
    [Theory]
    [InlineData(Role.Observer, 1)]
    [InlineData(Role.Developer, 4)]
    public void CertificateRolesKeepTheirExistingPermissionGates(Role role, int count)
    {
        Services.AddSingleton(_ => new RoleContext(role, RoleAssignment.ProcessCaller()));
        IRenderedComponent<Certificates> page = Render<Certificates>();
        Assert.Equal("Held certificates", page.Find("h1").TextContent);
        Assert.Equal(count, page.FindAll("tbody a").Count);
        Assert.Contains(page.FindAll("tbody a"), link =>
            link.GetAttribute("href") == "certificate");
        Assert.All(page.FindAll("tbody a"), link =>
            Assert.False(string.IsNullOrEmpty(link.GetAttribute("title"))));
    }
}
