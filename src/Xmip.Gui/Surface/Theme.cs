namespace Xmip.Gui.Surface;

/// <summary>How the views are painted: as the operating system says, light
/// or dark (ADR-0052, amendment 2026-11-12). Its words, its names and what
/// a word kept is read as are <see cref="Choices.Theme"/>'s.</summary>
public enum Theme
{
    /// <summary>As the operating system says, light or dark.</summary>
    System,

    /// <summary>Dark text on light paper.</summary>
    Light,

    /// <summary>Light text on dark paper.</summary>
    Dark,
}
