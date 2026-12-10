using Microsoft.AspNetCore.Components;

namespace Xmip.Operations.Components.Editing;

// The AddEntry component's code; the component itself is AddEntry.razor.
#pragma warning disable CA1515 // Razor declares the component public; this part follows it.
public sealed partial class AddEntry
#pragma warning restore CA1515
{
    private int _at;
    private string _name = "";
    private string _values = "";

    /// <summary>Where a new entry may be added, as the runtime answers.</summary>
    [Parameter, EditorRequired]
    public IReadOnlyList<ArtifactPlace> Places { get; set; } = [];

    /// <summary>Sends an edit to the runtime; true when it was made.</summary>
    [Parameter, EditorRequired]
    public required Func<ClusterEdit, bool> Edit { get; set; }

    private void Add()
    {
        if (_at >= Places.Count)
        {
            return;
        }

        if (Edit(new EntryAddition(Places[_at].Section, _name.Trim(), Fields(_values))))
        {
            _name = "";
            _values = "";
        }
    }

    // Each line split at its first '=': the key, a sub-table's by dots, and
    // the value as written. Whether it is TOML is the runtime's to say.
    private static ArtifactField[] Fields(string written)
    {
        List<ArtifactField> fields = [];
        ReadOnlySpan<char> text = written;
        foreach (Range part in text.Split('\n'))
        {
            ReadOnlySpan<char> line = text[part].Trim();
            int equals = line.IndexOf('=');
            ReadOnlySpan<char> key = equals < 0 ? [] : line[..equals].Trim();
            if (!key.IsEmpty)
            {
                fields.Add(new ArtifactField(
                    key.ToString().Split('.'), line[(equals + 1)..].Trim().ToString(), ""));
            }
        }

        return [.. fields];
    }
}
