using System.Globalization;
using Xmip.Gui.Surface;

namespace Xmip.Gui.Components;

// A line on the canvas: the curve it is drawn as between its two ends, a
// point along it — where a still pulse stands and its figure is written —
// and the element id its pulses ride by.
public partial class TopologyGraph
{
    private const string SvgPrefix = "topology-";

    // A line's element id, which its pulses ride by: the link's id with
    // every character no id may carry a dash, and the id's hash after it, so
    // two links whose ids differ only there — a Location named with a space
    // and one with a dash — never share a line.
    private static string SvgId(string id)
    {
        return string.Create(SvgPrefix.Length + id.Length + 9, id, static (svg, text) =>
        {
            SvgPrefix.CopyTo(svg);
            ElementId.Write(text, svg[SvgPrefix.Length..]);
            svg[SvgPrefix.Length + text.Length] = '-';

            // A uint in eight hexadecimal digits always fits the eight left.
            _ = Stable(text).TryFormat(svg[^8..], out _, "x8", CultureInfo.InvariantCulture);
        });
    }

    private static uint Stable(ReadOnlySpan<char> value)
    {
        int hash = 17;

        foreach (char character in value)
        {
            hash = unchecked((hash * 31) + character);
        }

        return unchecked((uint)hash);
    }

    // The curve's control point: bent off the straight line by a stable
    // amount per link, so two links between one pair do not overlap.
    private static (double X, double Y) Control(RenderedLink link)
    {
        double dx = link.To.X - link.From.X;
        double dy = link.To.Y - link.From.Y;
        double length = Math.Max(Math.Sqrt((dx * dx) + (dy * dy)), 1D);
        uint stable = Stable(link.Link.Id);
        double bend = ((stable % 5U) - 2D) * 14D;

        return (
            ((link.From.X + link.To.X) / 2D) - (dy / length * bend),
            ((link.From.Y + link.To.Y) / 2D) + (dx / length * bend));
    }

    private static string Curve(RenderedLink link)
    {
        (double bentX, double bentY) = Control(link);
        Spot from = link.From;
        Spot to = link.To;

        return string.Create(
            CultureInfo.InvariantCulture,
            $"M {from.X:0.##} {from.Y:0.##} Q {bentX:0.##} {bentY:0.##} {to.X:0.##} {to.Y:0.##}");
    }

    // Where the curve is at `along`, from zero at its sender to one at its
    // receiver: the quadratic curve's point, its two ends and its control
    // point weighed by how far along it is. A still pulse stands there, and
    // the figure written on the line just above the half.
    private static Spot Point(RenderedLink link, double along)
    {
        (double controlX, double controlY) = Control(link);
        double rest = 1D - along;

        return new Spot(
            (rest * rest * link.From.X) + (2D * rest * along * controlX)
                + (along * along * link.To.X),
            (rest * rest * link.From.Y) + (2D * rest * along * controlY)
                + (along * along * link.To.Y));
    }

    private static (string X, string Y) Middle(RenderedLink link)
    {
        Spot half = Point(link, 0.5D);

        return (Number(half.X), Number(half.Y - 6D));
    }

    private static string Number(double value) =>
        value.ToString("0.##", CultureInfo.InvariantCulture);
}
