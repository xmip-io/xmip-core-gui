namespace Xmip.Gui.Surface;

/// <summary>Whether the Topology visualizes the integration: what moved
/// rides its lines as pulses, or they stand along the lines (ADR-0052,
/// amendments 2026-11-10 and 2026-12-08).</summary>
public enum VisualizeIntegration
{
    /// <summary>The pulses ride their lines.</summary>
    On,

    /// <summary>The pulses stand along their lines.</summary>
    Off,
}

/// <summary>The color of whatever is chosen, active or primary; never the
/// logo's, which stays the brand's green, and never a mood's.</summary>
public enum Accent
{
    /// <summary>The brand's green, the logo's own.</summary>
    Green,

    /// <summary>Black on white in the light theme, white on black in the
    /// dark.</summary>
    Monochrome,

    /// <summary>Blue.</summary>
    Blue,

    /// <summary>Teal.</summary>
    Teal,

    /// <summary>Violet.</summary>
    Violet,

    /// <summary>Pink.</summary>
    Pink,

    /// <summary>Brown.</summary>
    Brown,

    /// <summary>Yellow.</summary>
    Yellow,
}

/// <summary>
/// The operator's own choices beside the bar's order, in the order Settings
/// offers them (ADR-0052, amendments 2026-11-12 and 2026-12-08): the theme,
/// the accent color and whether the Topology visualizes the integration.
/// Each is kept by every host's store (<see cref="IPreferenceStore"/>) and
/// drawn on the frame every host draws in (<c>Themed</c>). The owner,
/// 2026-12-08: <i>More actions shall go to settings. For example 'Pause
/// Movement'</i>, and <i>Under settings one should be able to select color,
/// the logo shall always be green but the rest should be configurable</i>.
/// </summary>
public static class Choices
{
    /// <summary>The theme (the owner, 2026-11-12: <i>Themes are missing, I
    /// like Dark Mode. Make it a choice</i>).</summary>
    public static Choice<Theme> Theme { get; } = new(
        "theme",
        "Theme",
        "The theme of every view: the operating system's, light or dark",
        false,
        (Surface.Theme.System, new(
            "system", "System", "As the operating system says, light or dark")),
        (Surface.Theme.Light, new("light", "Light", "Dark text on light paper")),
        (Surface.Theme.Dark, new("dark", "Dark", "Light text on dark paper")));

    /// <summary>The color of whatever is chosen, active or primary: the
    /// stylesheet's accent tokens. The logo and the mark stay the brand's
    /// green whatever is chosen. The owner, 2026-12-08: <i>The accent colors
    /// offered are too few, Black on White (inverts depending on Dark Mode or
    /// not, call it monochrome), blue, brown, yellow</i>, and <i>The Settings
    /// headline Color has to be changed to Accent Color.</i></summary>
    public static Choice<Accent> Accent { get; } = new(
        "accent",
        "Accent Color",
        "The color of whatever is chosen, active or primary: the view in force, a "
        + "selection, a primary button, a link, the Topology's lines; the logo stays the "
        + "brand's green",
        true,
        (Surface.Accent.Green, new("green", "Green", "The brand's green, the default")),
        (Surface.Accent.Monochrome, new(
            "monochrome",
            "Monochrome",
            "Black on white in the light theme, white on black in the dark, for whatever "
            + "is chosen, active or primary; the logo stays green")),
        (Surface.Accent.Blue, new("blue", "Blue", Painted("Blue"))),
        (Surface.Accent.Teal, new("teal", "Teal", Painted("Teal"))),
        (Surface.Accent.Violet, new("violet", "Violet", Painted("Violet"))),
        (Surface.Accent.Pink, new("pink", "Pink", Painted("Pink"))),
        (Surface.Accent.Brown, new("brown", "Brown", Painted("Brown"))),
        (Surface.Accent.Yellow, new("yellow", "Yellow", Painted("Yellow"))));

    /// <summary>Whether the Topology visualizes the integration, moved here
    /// from the Topology's own Pause movement on 2026-12-08 and named so the
    /// same day (the owner: <i>Under settings, the option Movement has to
    /// change, Visualize Integration, On or Off</i>). A reader who asked the
    /// system for reduced motion sees the pulses stand whatever is
    /// chosen.</summary>
    public static Choice<VisualizeIntegration> VisualizeIntegration { get; } = new(
        "visualize-integration",
        "Visualize Integration",
        "Whether the Topology shows what moved between the integration's parts as pulses "
        + "riding its lines; where the system asks for reduced motion they stand whatever "
        + "is chosen",
        false,
        (Surface.VisualizeIntegration.On, new(
            "on",
            "On",
            "What moved rides the Topology's lines as pulses, as often as its rate says")),
        (Surface.VisualizeIntegration.Off, new(
            "off",
            "Off",
            "The Topology's pulses stand along their lines, where the traffic is")));

    /// <summary>Every choice, in the order Settings offers them.</summary>
    public static IReadOnlyList<IChoice> All { get; } = [Theme, Accent, VisualizeIntegration];

    private static string Painted(string color)
    {
        return $"{color} for whatever is chosen, active or primary; the logo stays green";
    }
}
