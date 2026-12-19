using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Xmip.Surface;

namespace Xmip.Gui.Components;

// The SecretSet component's code; the component itself is SecretSet.razor.
public sealed partial class SecretSet
{
    /// <summary>What setting does, in the words the view says it.</summary>
    public const string SetSaid =
        "Kept sealed by the node, replacing one of the same name; a Location naming it "
        + "presents it as it next connects. It is never shown again.";

    /// <summary>The largest file read as a value: a PEM chain is a few
    /// kilobytes.</summary>
    public const long Largest = 1024 * 1024;

    private const string Typed = "typed";
    private const string Filed = "file";

    private string _name = string.Empty;
    private string _kind = SecretRecord.Kinds[0];
    private string _from = Typed;
    private string _typed = string.Empty;
    private IBrowserFile? _file;
    private int _chosenTimes;

    /// <summary>Raised with the secret's name, its kind and its value.</summary>
    [Parameter]
    public EventCallback<(string Name, string Kind, string Value)> Acted { get; set; }

    /// <summary>The kind selected by the view, or null where the operator chooses it.</summary>
    [Parameter]
    public string? Kind { get; set; }

    /// <inheritdoc />
    protected override void OnParametersSet()
    {
        if (Kind is { } kind && SecretRecord.Kinds.Contains(kind, StringComparer.Ordinal))
        {
            _kind = kind;
        }
    }

    private string Unread { get; set; } = string.Empty;

    private bool Ready =>
        _name.Trim().Length > 0 && (_from == Filed ? _file is not null : _typed.Length > 0);

    private void Chosen(InputFileChangeEventArgs chosen)
    {
        _file = chosen.File;
        Unread = string.Empty;
    }

    private async Task SetAsync()
    {
        if (!Ready)
        {
            return;
        }

        string value;
        Unread = string.Empty;

        if (_from == Filed)
        {
            // Ready holds a file wherever the value is read from one.
            if (_file is not { } chosen)
            {
                return;
            }

            // A file larger than a value may be is the operator's to choose
            // again, said here and never thrown.
            if (chosen.Size > Largest)
            {
                Unread = $"FAILED: the file could not be read: it holds "
                    + $"{English.Figure((ulong)chosen.Size)} bytes, more than the "
                    + $"{English.Figure(Largest)} a value may";
                Forget();
                return;
            }

            try
            {
                await using Stream stream = chosen.OpenReadStream(Largest);
                using StreamReader reader = new(stream);
                value = await reader.ReadToEndAsync();
            }
            catch (IOException unread)
            {
                Unread = $"FAILED: the file could not be read: {unread.Message}";
                Forget();
                return;
            }
        }
        else
        {
            value = _typed;
        }

        // Let go before handing on: nothing here holds the value through the
        // act or after it.
        Forget();
        await Acted.InvokeAsync((_name.Trim(), _kind, value));
    }

    // The value typed and the file chosen, gone; a new file input replaces
    // the old, so the name of the file chosen is not left on it.
    private void Forget()
    {
        _typed = string.Empty;
        _file = null;
        _chosenTimes++;
    }
}
