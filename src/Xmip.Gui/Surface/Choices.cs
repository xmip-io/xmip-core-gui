namespace Xmip.Gui.Surface;

/// <summary>Whether views visualize movement. Off keeps activity visible
/// without animation; health and counts continue updating (ADR-0052).</summary>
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
/// The operator's own choices beside the bar's order: the theme, accent
/// color and movement across the views (ADR-0052, amendment 2026-12-16).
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

    /// <summary>Whether movement is visualized across all views. The main
    /// bar offers the choice; reduced motion is honored whatever is chosen.</summary>
    public static Choice<VisualizeIntegration> VisualizeIntegration { get; } = new(
        "visualize-integration",
        "Visualize Integration",
        "Visual movement in all views, including Monitor and Topology; health and counts "
        + "continue updating, and the system's reduced motion preference still applies",
        false,
        (Surface.VisualizeIntegration.On, new(
            "on",
            "On",
            "Visual movement On in all views; traffic pulses follow measured rates")),
        (Surface.VisualizeIntegration.Off, new(
            "off",
            "Off",
            "Visual movement Off in all views; health and counts continue updating")));

    /// <summary>Every stored choice, including the main bar's visualization button.</summary>
    public static IReadOnlyList<IChoice> All { get; } = [Theme, Accent, VisualizeIntegration];

    /// <summary>The personal appearance choices offered in Me.</summary>
    public static IReadOnlyList<IChoice> Settings { get; } = [Theme, Accent];

    private static string Painted(string color)
    {
        return $"{color} for whatever is chosen, active or primary; the logo stays green";
    }
}
