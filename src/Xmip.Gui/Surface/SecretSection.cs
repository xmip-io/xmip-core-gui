namespace Xmip.Gui.Surface;

/// <summary>The named-secret views, by the stored kind they show.</summary>
public sealed record SecretSection(string Word, string Name, string? Kind, string Said)
{
    /// <summary>The view's address, using the shared scope-link rule.</summary>
    public string Href => ScopeLink.Secrets(null, kind: Kind);

    /// <summary>All named secrets, then each stored kind.</summary>
    public static IReadOnlyList<SecretSection> All { get; } =
    [
        new("secrets", "All secrets", null,
            "All named secrets referenced by Party identities or Locations, kept sealed by nodes"),
        new("secrets-password", "Passwords, API keys and tokens", "password",
            "User and service passwords, API keys, client secrets, access and refresh tokens, "
                + "shared secrets and connection strings stored as secret text"),
        new("secrets-key", "Private keys", "key",
            "Private keys, including SSH keys, stored as unencrypted PEM inside the sealed store"),
        new("secrets-certificate", "Certificate bundles", "certificate",
            "Certificate chains and their private keys kept by nodes for TLS connections"),
    ];

    /// <summary>The view for a stored kind; null where no view names it.</summary>
    public static SecretSection? Named(string? kind) => All.FirstOrDefault(section =>
        string.Equals(section.Kind, kind, StringComparison.OrdinalIgnoreCase));
}
