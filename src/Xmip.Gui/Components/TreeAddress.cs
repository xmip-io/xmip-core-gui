namespace Xmip.Gui.Components;

public sealed record TreeAddress(string Root, string? Branch, string? Kind, string? Item)
{
    public string At(string branch, string? kind = null, string? item = null)
    {
        // The report address already carries the cluster and report query.
        string address = $"{Root}&branch={Uri.EscapeDataString(branch)}";
        if (kind is not null)
        {
            address += $"&category={Uri.EscapeDataString(kind)}";
        }

        return item is null ? address : $"{address}&item={Uri.EscapeDataString(item)}";
    }
}
