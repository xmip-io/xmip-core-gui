using System.Globalization;
using Microsoft.AspNetCore.Components;
using Xmip.Abi.Operate;
using Xmip.Operate;

namespace Xmip.Operations.Components.Pages;

// The Authority page's code; the page itself is Authority.razor.
#pragma warning disable CA1515 // Razor declares the component public; this part follows it.
public sealed partial class Authority
#pragma warning restore CA1515
{
    private static readonly string[] s_reasons =
    [
        "unspecified", "keyCompromise", "affiliationChanged", "superseded",
        "cessationOfOperation", "privilegeWithdrawn",
    ];

    private string _folder = string.Empty;
    private string _cluster = string.Empty;
    private string _publish = string.Empty;
    private string _reason = "unspecified";
    private string _export = string.Empty;
    private string _format = "der";
    private string _backup = string.Empty;
    private string _request = string.Empty;
    private string _names = string.Empty;
    private string _chain = string.Empty;
    private string _said = string.Empty;
    private AuthorityState? _state;
    private bool _busy;

    /// <summary>The certificate role selected under Certificates.</summary>
    [SupplyParameterFromQuery(Name = "purpose")]
    public string? Purpose { get; set; }

    private string Heading => Purpose switch
    {
        "node" => "Node certificates",
        "receive" => "Receive/server certificates",
        _ => "Certificate authorities",
    };

    private IEnumerable<AuthorityRecord> Issued
    {
        get
        {
            if (_state is not { } state)
            {
                yield break;
            }

            foreach (AuthorityRecord record in state.Issued)
            {
                if (string.IsNullOrEmpty(Purpose)
                    || string.Equals(record.Purpose, Purpose, StringComparison.Ordinal))
                {
                    yield return record;
                }
            }
        }
    }

    private static RuntimeCertificates Certificates => RuntimeLibrary.Rules.Certificates;

    private Task Inspect() => BusyAsync(() =>
    {
        _state = AuthorityCertificate.Inspect(Certificates, _folder.Trim());
        return _state.Ok ? $"OK. {_state.Issued.Count} certificate(s) signed." : _state.Refused;
    });

    private Task SetUp() => BusyAsync(() =>
    {
        _state = AuthorityCertificate.SetUp(
            Certificates, _folder.Trim(), _cluster.Trim(), _publish.Trim());
        Audited("authority.set-up", _state.Refused, _folder);
        return _state.Ok
            ? $"OK. The authority is set up: SHA-256 {_state.Fingerprint}."
            : _state.Refused;
    });

    private Task Revoke(string serial) => BusyAsync(() =>
    {
        AuthorityRecord revoked = AuthorityCertificate.Revoke(
            Certificates, _folder.Trim(), serial, _reason);
        Audited("authority.revoke", revoked.Refused, serial);
        _state = AuthorityCertificate.Inspect(Certificates, _folder.Trim());
        return revoked.Ok
            ? $"OK. {serial} is revoked for {revoked.Reason} and listed."
            : revoked.Refused;
    });

    private Task Export() => BusyAsync(() =>
    {
        AuthorityExport written = AuthorityCertificate.Export(
            Certificates, _folder.Trim(), _export.Trim(), _format);
        Audited("authority.export", written.Refused, _export);
        return written.Ok ? $"OK. Wrote {written.Written}." : written.Refused;
    });

    private Task BackUp() => BusyAsync(() =>
    {
        AuthorityExport copied = AuthorityCertificate.BackUp(
            Certificates, _folder.Trim(), _backup.Trim());
        Audited("authority.back-up", copied.Refused, _backup);
        return copied.Ok
            ? $"OK. {copied.Copied.Count} file(s), the key among them, in {copied.Written}."
            : copied.Refused;
    });

    private Task Sign() => BusyAsync(() =>
    {
        string[] names = _names.Split(
            ',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        CarriedSigned signed = AuthorityCertificate.Sign(
            Certificates, _folder.Trim(), _request.Trim(), names,
            _chain.Trim().Length > 0 ? _chain.Trim() : null);
        Audited("authority.sign", signed.Refused, _request);
        _state = AuthorityCertificate.Inspect(Certificates, _folder.Trim());
        return signed.Ok
            ? $"OK. Signed {signed.Serial} for {string.Join(", ", signed.Names)}; "
                + $"carry {signed.Written} back."
            : signed.Refused;
    });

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

    // Invariant: the format's ':' is the culture's time separator otherwise.
    private static string Day(DateTimeOffset at) =>
        at.UtcDateTime.ToString("yyyy-MM-dd HH:mm 'UTC'", CultureInfo.InvariantCulture);
}
