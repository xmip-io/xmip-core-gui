namespace Xmip.Operations.Components.Layout;

// The MainLayout layout's code; the layout itself is MainLayout.razor.
#pragma warning disable CA1515 // Razor declares the component public; this part follows it.
public sealed partial class MainLayout
#pragma warning restore CA1515
{
    // What each of the desktop's own links opens.
    private const string ConfigureSaid =
        "Configure: edit cluster.xmip, its nodes and its artifacts";

    private const string CertificateSaid =
        "Certificate: your own certificate, its key in this device's keeper";

    private const string AuthoritySaid =
        "Authority: the cluster's own authority, kept on this machine";
}
