namespace Xmip.Gui.Components;

/// <summary>Desktop opens an Operations window. Web uses native browser links.</summary>
public interface IReportWindow
{
    public void Open(string address);
}
