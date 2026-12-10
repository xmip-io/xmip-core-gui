using Xmip.Abi.Operate;
using Xmip.Gui.Surface;

namespace Xmip.Operations.Components.Pages;

// The Certificate page's code; the page itself is Certificate.razor.
#pragma warning disable CA1515 // Razor declares the component public; this part follows it.
public sealed partial class Certificate
#pragma warning restore CA1515
{
    private string _person = string.Empty;
    private string _request = string.Empty;
    private string _chain = string.Empty;
    private string _anchors = string.Empty;
    private string _said = string.Empty;
    private bool _busy;

    // A keeper's calls may take time (the Android Keystore asks to be kept
    // off the main thread), so each runs on the pool. The keeper is the one
    // the page drew its buttons for.
    private async Task Request(IOperatorKeeper keeper)
    {
        await BusyAsync(() =>
        {
            OperatorKept made = OperatorCertificate.RequestKept(
                RuntimeLibrary.Rules.Certificates, keeper, _person.Trim());
            _request = made.Request;
            Audited("certificate.request", made.Refused, made.Person);
            return made.Ok
                ? $"OK. Share the request with whoever signs for the cluster's authority"
                    + (made.Made ? "; a new key was made." : "; the kept key is asked again.")
                : made.Refused;
        });
    }

    private async Task ShareRequest()
    {
        await Share.Default.RequestAsync(new ShareTextRequest
        {
            Title = "Xmip operator certificate request",
            Text = _request,
        });
    }

    private async Task KeepChain(IOperatorKeeper keeper)
    {
        await BusyAsync(() =>
        {
            if (Tls.Paths.Certificate is not { } path)
            {
                return $"REFUSED: the document names no {SecureSurface.CertificateKey}.";
            }

            string refused = OperatorCertificate.Keep(
                RuntimeLibrary.Rules.Certificates, keeper, _chain, path);
            Audited("certificate.keep", refused, path);
            return refused.Length == 0
                ? "OK. The chain is kept; it is presented from the next start."
                : refused;
        });
    }

    private async Task KeepAuthority()
    {
        await BusyAsync(() =>
        {
            if (Tls.Paths.TrustAnchor is not { } path)
            {
                return $"REFUSED: the document names no {SecureSurface.TrustAnchorKey}.";
            }

            string refused = OperatorCertificate.KeepAnchors(
                RuntimeLibrary.Rules.Certificates, _anchors, path);
            Audited("certificate.anchors", refused, path);
            return refused.Length == 0
                ? "OK. The authority is trusted from the next start."
                : refused;
        });
    }

    private async Task BusyAsync(Func<string> act)
    {
        _busy = true;
        _said = await Task.Run(act);
        _busy = false;
    }

    private void Audited(string action, string refused, string subject)
    {
        Audit.Record(
            action,
            refused.Length == 0 ? AuditPhase.Finished : AuditPhase.Failure,
            refused.Length == 0 ? AuditSeverity.Information : AuditSeverity.Warning,
            refused.Length == 0 ? subject : refused);
    }
}
