namespace Xmip.Gui.Components;

// The same segments write the SVG and position symbols and still pulses.
// Clear corridors get a smooth cubic; routed detours get rounded corners.
public partial class TopologyGraph
{
    private sealed record CurvePart(Spot From, Spot To, Spot? First = null, Spot? Second = null)
    {
        public Spot At(double along)
        {
            double rest = 1D - along;
            return First is not Spot first
                ? Between(From, To, along)
                : Second is not Spot second
                ? new((rest * rest * From.X) + (2D * rest * along * first.X)
                    + (along * along * To.X),
                    (rest * rest * From.Y) + (2D * rest * along * first.Y)
                    + (along * along * To.Y))
                : new((rest * rest * rest * From.X)
                + (3D * rest * rest * along * first.X)
                + (3D * rest * along * along * second.X) + (along * along * along * To.X),
                (rest * rest * rest * From.Y) + (3D * rest * rest * along * first.Y)
                + (3D * rest * along * along * second.Y) + (along * along * along * To.Y));
        }
    }

    private sealed record CurveSample(CurvePart Part, double Along, double Distance);

    private static double Distance(Spot from, Spot to)
    {
        double dx = to.X - from.X;
        double dy = to.Y - from.Y;
        return Math.Sqrt((dx * dx) + (dy * dy));
    }

    private static Spot Between(Spot from, Spot to, double along) =>
        new(from.X + ((to.X - from.X) * along), from.Y + ((to.Y - from.Y) * along));

    private Spot StorageOrigin => new(FocusEdge.X, Frame.Bottom);

    private static Spot StorageEnd(Spot store) => new(store.X, store.Y - store.HalfHeight - 4D);

    private static CurvePart Direct(Spot from, Spot to, bool horizontal)
    {
        return new(from, to,
            horizontal ? new((from.X + to.X) / 2D, from.Y)
                : new(from.X, (from.Y + to.Y) / 2D),
            horizontal ? new((from.X + to.X) / 2D, to.Y)
                : new(to.X, (from.Y + to.Y) / 2D));
    }

    private static List<CurvePart> CurvesFor(RenderedLink link)
    {
        Spot from = link.Route[0];
        Spot to = link.Route[^1];
        if (link.SmoothDirect)
        {
            // Keep the attachment direction chosen before clipping the endpoints.
            // A narrow external corridor must not turn a side attachment into a vertical curl.
            bool horizontal = link.SmoothHorizontal;
            return [Direct(from, to, horizontal)];
        }
        List<CurvePart> curves = [];
        Spot current = from;
        for (int index = 1; index < link.Route.Count - 1; index++)
        {
            Spot before = link.Route[index - 1];
            Spot corner = link.Route[index];
            Spot after = link.Route[index + 1];
            double entering = Distance(before, corner);
            double leaving = Distance(corner, after);
            double radius = Math.Min(48D, Math.Min(entering, leaving) / 2D);
            if (radius <= 0D)
            {
                continue;
            }
            Spot start = Between(corner, before, radius / entering);
            Spot end = Between(corner, after, radius / leaving);
            if (Distance(current, start) > 0D)
            {
                curves.Add(new(current, start));
            }
            curves.Add(new(start, end, corner));
            current = end;
        }
        curves.Add(new(current, to));
        return curves;
    }

    private static List<CurveSample> Sampled(List<CurvePart> curves)
    {
        List<CurveSample> samples = [new(curves[0], 0D, 0D)];
        Spot previous = curves[0].From;
        double distance = 0D;
        foreach (CurvePart part in curves)
        {
            int steps = part.First is null ? 1 : 24;
            for (int step = 1; step <= steps; step++)
            {
                double along = step / (double)steps;
                Spot point = part.At(along);
                distance += Distance(previous, point);
                samples.Add(new(part, along, distance));
                previous = point;
            }
        }
        return samples;
    }
}
