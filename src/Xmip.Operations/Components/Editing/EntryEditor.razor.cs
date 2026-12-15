using Microsoft.AspNetCore.Components;

namespace Xmip.Operations.Components.Editing;

// The EntryEditor component's code; the component itself is EntryEditor.razor.
#pragma warning disable CA1515 // Razor declares the component public; this part follows it.
public sealed partial class EntryEditor
#pragma warning restore CA1515
{
    private string _key = "";
    private string _value = "";
    private readonly Dictionary<string, string> _element = [with(StringComparer.Ordinal)];

    private string KeysId => $"offered-{string.Join('-', Entry.Section)}";

    private string ValuesId => $"{KeysId}-values";

    private static string Said(OfferedKey offered)
    {
        return offered.Required ? $"{offered.Kind} · required" : offered.Kind;
    }

    private IReadOnlyList<string> ChoicesOf(string key)
    {
        return Entry.Offered.FirstOrDefault(offered => offered.Key == key)?.Choices ?? [];
    }

    // What the offered key being added means, as the runtime says; empty
    // until a key it offers is named.
    private string MeaningOf(string key)
    {
        return Entry.Offered.FirstOrDefault(offered => offered.Key == key)?.Meaning ?? "";
    }

    // A tooltip where there is something to say, and no attribute where not.
    private static string? Tip(string meaning)
    {
        return meaning.Length > 0 ? meaning : null;
    }

    private void Hold(string key, object? value)
    {
        _element[key] = value?.ToString() ?? string.Empty;
    }

    private void AddElement(OfferedKey array)
    {
        List<ArtifactField> values = [];
        foreach (OfferedKey inner in array.Elements)
        {
            if (_element.TryGetValue(inner.Key, out string? given)
                && !string.IsNullOrWhiteSpace(given))
            {
                values.Add(new ArtifactField((string[])[inner.Key], given, inner.Kind));
            }
        }

        ElementAddition addition = new(Entry.Section, (string[])[array.Key],
            (ArtifactField[])[.. values]);
        if (Edit(addition))
        {
            _element.Clear();
        }
    }

    /// <summary>The entry, as the runtime's views answer it.</summary>
    [Parameter, EditorRequired]
    public required ArtifactEntry Entry { get; set; }

    /// <summary>What the entry is, as a person reads it.</summary>
    [Parameter, EditorRequired]
    public string Kind { get; set; } = "";

    /// <summary>Sends an edit to the runtime; true when it was made.</summary>
    [Parameter, EditorRequired]
    public required Func<ClusterEdit, bool> Edit { get; set; }

    private bool Set(IReadOnlyList<string> key, object? value)
    {
        return Edit(new ValueAssignment(Entry.Section, key, $"{value}"));
    }

    private bool Remove(IReadOnlyList<string> key)
    {
        return Edit(new ValueRemoval(Entry.Section, key));
    }

    private void Add()
    {
        string[] key = _key.Split(
            '.', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        if (key.Length > 0 && Set(key, _value))
        {
            _key = "";
            _value = "";
        }
    }
}
