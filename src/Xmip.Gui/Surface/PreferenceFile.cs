using Xmip.Surface;

namespace Xmip.Gui.Surface;

/// <summary>
/// The Desktop's store of the operator's view: a local TOML file of the
/// operator's own, <c>preferences.toml</c> in the app's data folder (the
/// owner, 2026-11-12: "The Desktop version can have a local TOML file, like
/// for cookies") — the <c>[bar]</c> table's <c>order</c>, and the
/// <c>choice</c> of each choice's own table, named by its key:
/// <c>[theme]</c>, <c>[accent]</c> and <c>[visualize-integration]</c>, each
/// holding the words the rules write. The file is read and edited in place
/// by the runtime's one reader (<see cref="TomlDocument"/>), so anything else
/// in it stays as written, a table no choice has among it; a file that is
/// not TOML is read as the defaults and replaced when something is kept.
/// </summary>
public sealed class PreferenceFile(string path) : IPreferenceStore
{
    /// <summary>The file's name in the app's data folder.</summary>
    public const string Name = "preferences.toml";

    private readonly Lock _guard = new();

    /// <inheritdoc />
    public event EventHandler? Changed;

    /// <inheritdoc />
    public IReadOnlyList<BarTab> Order
    {
        get
        {
            lock (_guard)
            {
                return BarOrder.Read(Kept("bar", "order"));
            }
        }
    }

    /// <inheritdoc />
    public void Keep(IReadOnlyList<BarTab>? order)
    {
        Write("bar", "order", order is null ? null : BarOrder.Say(order));
    }

    /// <inheritdoc />
    public string? Said(IChoice choice)
    {
        ArgumentNullException.ThrowIfNull(choice);

        lock (_guard)
        {
            return Kept(choice.Key, "choice");
        }
    }

    /// <inheritdoc />
    public void Keep(IChoice choice, string word)
    {
        ArgumentNullException.ThrowIfNull(choice);

        Write(choice.Key, "choice", choice.Kept(word));
    }

    // One key of one table set, or removed where it is null, and the file
    // written; then whatever draws it is told.
    private void Write(string table, string key, string? value)
    {
        lock (_guard)
        {
            // A file that is not TOML is started over. The tables and keys
            // are this class's own, so an empty file refusing them is a
            // defect here, not an outcome.
            string text = File.Exists(path) ? File.ReadAllText(path) : string.Empty;
            if (!TomlDocument.TrySet(text, [table], key, value, out string? written, out _)
                && !TomlDocument.TrySet(
                    string.Empty, [table], key, value, out written, out string? refused))
            {
                throw new InvalidOperationException(refused);
            }

            // A path with no folder above it is a root, which is there.
            if (Path.GetDirectoryName(Path.GetFullPath(path)) is string folder)
            {
                Directory.CreateDirectory(folder);
            }

            File.WriteAllText(path, written);
        }

        Changed?.Invoke(this, EventArgs.Empty);
    }

    // What one key of one table holds; null where the file, the table or
    // the key is absent, or the file is not TOML.
    private string? Kept(string table, string key)
    {
        try
        {
            return File.Exists(path)
                ? TomlDocument.Read(Path.GetFullPath(path))[$"{table}:{key}"]
                : null;
        }
        catch (InvalidDataException)
        {
            return null;
        }
    }
}
