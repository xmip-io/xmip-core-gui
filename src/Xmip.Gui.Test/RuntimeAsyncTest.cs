using System.Reflection;
using Xmip.Gui.Components;
using Xmip.Gui.Pages;
using Xmip.Gui.Surface;

namespace Xmip.Gui.Test;

/// <summary>Actual production methods use CLR-managed suspension, rather
/// than merely carrying an evaluated build property.</summary>
public sealed class RuntimeAsyncTest
{
    [Theory]
    [InlineData(typeof(Reports), "OpenAsync")]
    [InlineData(typeof(ReportSelection), "RunChosenAsync")]
    [InlineData(typeof(ClusterView), "ObserveAsync")]
    public void OperationsMethodsUseRuntimeAsync(Type owner, string name)
    {
        ArgumentNullException.ThrowIfNull(owner);
        MethodInfo? method = owner.GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic);

        Assert.NotNull(method);
        Assert.True(method.MethodImplementationFlags.HasFlag(MethodImplAttributes.Async));
    }
}
