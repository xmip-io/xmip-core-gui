namespace Xmip.Operations.Components.Layout;

// The MainLayout layout's code; the layout itself is MainLayout.razor.
#pragma warning disable CA1515 // Razor declares the component public; this part follows it.
public sealed partial class MainLayout
#pragma warning restore CA1515
{
    // The host chooses availability; the shared menu owns names and order.
    private static IReadOnlyList<string> Administration { get; } = (string[])["certificate"];
}
