using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Xmip.Gui.Surface;
using Xmip.Surface;

namespace Xmip.Gui.Test;

/// <summary>
/// A view's watch that ended on its own — a surface that said its first view
/// and gave up — is begun again on the next parameter change, rather than the
/// view staying silent for as long as it is open; a view disposed cancels its
/// watch and waits for it to end.
/// </summary>
public sealed class ClusterViewWatchTest : BunitContext
{
    private readonly ScriptedSurface _surface = new();

    public ClusterViewWatchTest()
    {
        Services.AddSingleton(_ => ClusterSurfaces.Over(_surface));
    }

    [Fact]
    public async Task AViewDisposedEndsItsWatchAndDrainsIt()
    {
        _surface.Holds = true;
        IRenderedComponent<Watching> view = Render<Watching>();
        view.WaitForAssertion(() => Assert.Equal(1, _surface.Watches));
        Assert.Equal(0, _surface.Ended);

        await DisposeComponentsAsync();

        Assert.True(
            SpinWait.SpinUntil(() => _surface.Ended == 1, TimeSpan.FromSeconds(5)),
            $"{_surface.Ended} watch(es) ended");
    }

    [Fact]
    public void AWatchThatEndedIsBegunAgainOnTheNextParameterChange()
    {
        IRenderedComponent<Watching> view = Render<Watching>();
        Assert.Equal(1, _surface.Watches);

        view.WaitForAssertion(() =>
        {
            view.Render();
            Assert.True(_surface.Watches >= 2, $"{_surface.Watches} watch(es) begun");
        });
    }

    /// <summary>The least a view is: it reads, and renders nothing.</summary>
#pragma warning disable CA1812 // Made by bUnit: Render<Watching> above renders it.
    private sealed class Watching : ClusterView
#pragma warning restore CA1812
    {
        protected override void Read()
        {
        }
    }
}
