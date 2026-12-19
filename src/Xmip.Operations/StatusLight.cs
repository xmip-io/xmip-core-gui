namespace Xmip.Operations;

/// <summary>Four lights rendering the runtime's color names on a small native icon.</summary>
internal readonly record struct StatusLight(string Name, byte Red, byte Green, byte Blue)
{
    public static IReadOnlyList<StatusLight> All { get; } = (StatusLight[])
    [
        new("green", 92, 179, 44), new("yellow", 214, 158, 46),
        new("orange", 221, 107, 32), new("red", 197, 48, 48),
    ];

    public static StatusLight Of(string color) => color switch
    {
        "green" or "blue" => All[0],
        "orange" or "burnt" => All[2],
        "red" => All[3],
        _ => All[1],
    };
}
