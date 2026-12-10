using Microsoft.AspNetCore.Components;

namespace Xmip.Operations.Components.Editing;

// The EntryList component's code; the component itself is EntryList.razor.
#pragma warning disable CA1515 // Razor declares the component public; this part follows it.
public sealed partial class EntryList
#pragma warning restore CA1515
{
    /// <summary>The entries, as the runtime's views answer them.</summary>
    [Parameter, EditorRequired]
    public IReadOnlyList<ArtifactEntry> Entries { get; set; } = [];

    /// <summary>Opens an entry to edit its values: the page's callback, which
    /// renders the page again, as an <see cref="Action{T}"/> called from here
    /// would render only this list.</summary>
    [Parameter, EditorRequired]
    public EventCallback<ArtifactEntry> Open { get; set; }

    /// <summary>Sends an edit to the runtime; true when it was made.</summary>
    [Parameter, EditorRequired]
    public required Func<ClusterEdit, bool> Edit { get; set; }
}
