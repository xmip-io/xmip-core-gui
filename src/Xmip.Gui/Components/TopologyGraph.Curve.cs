using System.Globalization;
using System.Text;
using Xmip.Gui.Surface;

namespace Xmip.Gui.Components;

// A line on the canvas: the curve it is drawn as between its two ends, a
// point along it — where a still pulse stands and its figure is written —
// and the element id its pulses ride by.
public partial class TopologyGraph
{
    private const string SvgPrefix = "topology-";
    private const double LineGap = 4D;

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

    private static string Curve(RenderedLink link) => Curve(link.Curves);

    private static string Curve(IReadOnlyList<CurvePart> curves)
    {
        StringBuilder path = new();
        path.Append("M ").Append(Number(curves[0].From.X)).Append(' ')
            .Append(Number(curves[0].From.Y));
        foreach (CurvePart part in curves)
        {
            if (part.First is Spot first)
            {
                path.Append(part.Second is null ? " Q " : " C ");
                path.Append(Number(first.X)).Append(' ').Append(Number(first.Y)).Append(' ');
                if (part.Second is Spot second)
                {
                    path.Append(Number(second.X)).Append(' ').Append(Number(second.Y)).Append(' ');
                }
            }
            else
            {
                path.Append(" L ");
            }
            path.Append(Number(part.To.X)).Append(' ').Append(Number(part.To.Y));
        }
        return path.ToString();
    }

    // Both animated and still pulses follow this same routed path by length.
    private static Spot Point(RenderedLink link, double along)
    {
        double wanted = link.Samples[^1].Distance * Math.Clamp(along, 0D, 1D);
        for (int index = 1; index < link.Samples.Count; index++)
        {
            CurveSample from = link.Samples[index - 1];
            CurveSample to = link.Samples[index];
            double length = to.Distance - from.Distance;
            if (length > 0D && wanted <= to.Distance)
            {
                double start = ReferenceEquals(from.Part, to.Part) ? from.Along : 0D;
                double part = (wanted - from.Distance) / length;
                return to.Part.At(start + ((to.Along - start) * part));
            }
        }
        return link.Curves[^1].To;
    }

    // Keep a small gap outside the box now that the line has no arrow tip.
    private static Spot Edge(Spot centre, Spot toward)
    {
        if (centre.HalfWidth == 0D || centre.HalfHeight == 0D)
        {
            return centre;
        }
        double dx = toward.X - centre.X;
        double dy = toward.Y - centre.Y;
        double across = dx == 0D ? double.PositiveInfinity
            : (centre.HalfWidth + LineGap) / Math.Abs(dx);
        double down = dy == 0D ? double.PositiveInfinity
            : (centre.HalfHeight + LineGap) / Math.Abs(dy);
        double along = Math.Min(1D, Math.Min(across, down));
        return new(centre.X + (dx * along), centre.Y + (dy * along));
    }

    private static (string X, string Y) Middle(RenderedLink link)
    {
        Spot half = Point(link, 0.5D);

        return (Number(half.X), Number(half.Y - 24D));
    }

    private static string Number(double value) =>
        value.ToString("0.##", CultureInfo.InvariantCulture);


}
