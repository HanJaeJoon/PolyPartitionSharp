using System.Globalization;
using System.Numerics;

namespace PolyPartitionSharp.Tests;

internal delegate bool SinglePolygonMethod(Polygon polygon, out List<Polygon> result);

internal delegate bool PolygonListMethod(IEnumerable<Polygon> polygons, out List<Polygon> result);

internal static class TestHelpers
{
    // The 10 public Try* methods: 5 single-polygon overloads and 5 list overloads.
    public static readonly Dictionary<string, SinglePolygonMethod> SingleMethods = new()
    {
        ["TryTriangulateEC"] = PolyPartition.TryTriangulateEC,
        ["TryTriangulateOPT"] = PolyPartition.TryTriangulateOPT,
        ["TryTriangulateMONO"] = PolyPartition.TryTriangulateMONO,
        ["TryConvexPartitionHM"] = PolyPartition.TryConvexPartitionHM,
        ["TryConvexPartitionOPT"] = PolyPartition.TryConvexPartitionOPT,
    };

    public static readonly Dictionary<string, PolygonListMethod> ListMethods = new()
    {
        ["TryRemoveHoles"] = PolyPartition.TryRemoveHoles,
        ["TryTriangulateEC"] = PolyPartition.TryTriangulateEC,
        ["TryTriangulateMONO"] = PolyPartition.TryTriangulateMONO,
        ["TryMonotonePartition"] = PolyPartition.TryMonotonePartition,
        ["TryConvexPartitionHM"] = PolyPartition.TryConvexPartitionHM,
    };

    public static TheoryData<string> SingleMethodNames => ToTheoryData(SingleMethods.Keys);

    public static TheoryData<string> ListMethodNames => ToTheoryData(ListMethods.Keys);

    // Simple CCW polygons, named so theories can refer to them.
    public static readonly Dictionary<string, float[]> Shapes = new()
    {
        ["Triangle"] = [0, 0, 2, 0, 0, 2],
        ["Square"] = [0, 0, 2, 0, 2, 2, 0, 2],
        ["LShape"] = [0, 0, 2, 0, 2, 1, 1, 1, 1, 2, 0, 2],
        // Opening at the top: the notch bottom is a merge vertex.
        ["UShape"] = [0, 0, 6, 0, 6, 6, 4, 6, 4, 2, 2, 2, 2, 6, 0, 6],
        // Opening at the bottom: the notch top is a split vertex.
        ["ArchShape"] = [0, 0, 2, 0, 2, 4, 4, 4, 4, 0, 6, 0, 6, 6, 0, 6],
        ["Comb"] = [0, 0, 9, 0, 9, 5, 8, 5, 7, 2, 6, 5, 5, 2, 4, 5, 3, 2, 2, 5, 1, 2, 0, 5],
    };

    public static TheoryData<string> ShapeNames => ToTheoryData(Shapes.Keys);

    public static TheoryData<string> ToTheoryData(IEnumerable<string> values)
    {
        var data = new TheoryData<string>();
        foreach (string value in values)
        {
            data.Add(value);
        }
        return data;
    }

    // Builds a polygon from x, y pairs; point i gets id firstId + i.
    public static Polygon Poly(float[] xy, bool isHole = false, int firstId = 0)
    {
        var points = new PolygonPoint[xy.Length / 2];
        for (int i = 0; i < points.Length; i++)
        {
            points[i] = new PolygonPoint(new Vector2(xy[2 * i], xy[(2 * i) + 1]), firstId + i);
        }
        return new Polygon(points, isHole);
    }

    public static Polygon Poly(params float[] xy)
    {
        return Poly(xy, isHole: false);
    }

    public static Polygon Shape(string name, int firstId = 0)
    {
        return Poly(Shapes[name], firstId: firstId);
    }

    // Axis-aligned rectangle, CCW for an outer polygon and CW for a hole.
    public static Polygon Rect(float x0, float y0, float x1, float y1, bool isHole = false, int firstId = 0)
    {
        return isHole
            ? Poly([x0, y0, x0, y1, x1, y1, x1, y0], isHole: true, firstId: firstId)
            : Poly([x0, y0, x1, y0, x1, y1, x0, y1], isHole: false, firstId: firstId);
    }

    // Star-shaped simple polygon around (cx, cy): angles strictly increasing with gaps under pi
    // (needs n >= 4), radii in [minRadius, maxRadius]. CCW unless clockwise is set.
    public static Polygon Star(Random random, int n, double cx, double cy, double minRadius, double maxRadius,
        bool clockwise = false, int firstId = 0)
    {
        var points = new PolygonPoint[n];
        double offset = random.NextDouble() * 2 * Math.PI;
        for (int i = 0; i < n; i++)
        {
            double angle = offset + (2 * Math.PI * (i + (random.NextDouble() * 0.5)) / n);
            double radius = minRadius + (random.NextDouble() * (maxRadius - minRadius));
            var position = new Vector2((float)(cx + (radius * Math.Cos(angle))), (float)(cy + (radius * Math.Sin(angle))));
            points[i] = new PolygonPoint(position, firstId + i);
        }
        var polygon = new Polygon(points, isHole: clockwise);
        if (clockwise)
        {
            polygon.Invert();
        }
        return polygon;
    }

    // Signed area: positive for CCW, negative for CW. Summed over an outer and its CW holes it gives
    // the area of the region.
    public static double Area(Polygon polygon)
    {
        double area = 0;
        for (int i = 0; i < polygon.Count; i++)
        {
            Vector2 a = polygon[i].Position;
            Vector2 b = polygon[(i + 1) % polygon.Count].Position;
            area += ((double)a.X * b.Y) - ((double)a.Y * b.X);
        }
        return area / 2;
    }

    public static double TotalArea(IEnumerable<Polygon> polygons)
    {
        return polygons.Sum(Area);
    }

    // Convex and CCW: no vertex turns clockwise (collinear vertices allowed), positive area.
    public static bool IsConvexCcw(Polygon polygon)
    {
        int n = polygon.Count;
        if (n < 3 || Area(polygon) <= 0)
        {
            return false;
        }
        for (int i = 0; i < n; i++)
        {
            if (Cross(polygon[(i + n - 1) % n].Position, polygon[i].Position, polygon[(i + 1) % n].Position) < 0)
            {
                return false;
            }
        }
        return true;
    }

    // Monotone with respect to the order the library sweeps in (y, then x): walking forward from the
    // top vertex every step goes down until the bottom vertex, and from there every step goes up.
    public static bool IsYMonotone(Polygon polygon)
    {
        int n = polygon.Count;
        int top = 0, bottom = 0;
        for (int i = 1; i < n; i++)
        {
            if (Below(polygon[i].Position, polygon[bottom].Position))
            {
                bottom = i;
            }
            if (Below(polygon[top].Position, polygon[i].Position))
            {
                top = i;
            }
        }
        for (int i = top; i != bottom; i = (i + 1) % n)
        {
            if (!Below(polygon[(i + 1) % n].Position, polygon[i].Position))
            {
                return false;
            }
        }
        for (int i = bottom; i != top; i = (i + 1) % n)
        {
            if (!Below(polygon[i].Position, polygon[(i + 1) % n].Position))
            {
                return false;
            }
        }
        return true;
    }

    // Sum of all polygon perimeters. For two triangulations of the same polygon the boundary
    // contributes equally, so this compares their total diagonal length.
    public static double EdgeLength(IEnumerable<Polygon> polygons)
    {
        double length = 0;
        foreach (Polygon polygon in polygons)
        {
            for (int i = 0; i < polygon.Count; i++)
            {
                length += Vector2.Distance(polygon[i].Position, polygon[(i + 1) % polygon.Count].Position);
            }
        }
        return length;
    }

    // Value snapshot (hole flags, positions, ids) to detect mutation.
    public static string Snapshot(IEnumerable<Polygon> polygons)
    {
        return string.Join(" | ", polygons.Select(polygon => (polygon.IsHole ? "hole: " : "poly: ")
            + string.Join("; ", polygon.Select(p => string.Format(CultureInfo.InvariantCulture, "{0:R},{1:R}#{2}", p.Position.X, p.Position.Y, p.Id)))));
    }

    public static void AssertClose(double expected, double actual, string context)
    {
        Assert.True(Math.Abs(expected - actual) <= 1e-7 * Math.Max(1, Math.Abs(expected)),
            $"{context}: expected {expected.ToString("R", CultureInfo.InvariantCulture)}, actual {actual.ToString("R", CultureInfo.InvariantCulture)}");
    }

    // n triangles, each CCW with positive area, covering the input area.
    public static void AssertTriangulation(IEnumerable<Polygon> input, List<Polygon> triangles, int expectedCount, string context)
    {
        Assert.True(expectedCount == triangles.Count, $"{context}: expected {expectedCount} triangles, got {triangles.Count}");
        Assert.True(triangles.All(t => t.Count == 3 && Area(t) > 0), $"{context}: a triangle is not CCW with positive area");
        AssertClose(TotalArea(input), TotalArea(triangles), $"{context}: area");
    }

    public static void AssertConvexPartition(IEnumerable<Polygon> input, List<Polygon> parts, string context)
    {
        Assert.True(parts.Count > 0, $"{context}: no parts");
        Assert.True(parts.All(IsConvexCcw), $"{context}: a part is not convex and CCW");
        AssertClose(TotalArea(input), TotalArea(parts), $"{context}: area");
    }

    private static double Cross(Vector2 a, Vector2 b, Vector2 c)
    {
        return (((double)b.X - a.X) * ((double)c.Y - b.Y)) - (((double)b.Y - a.Y) * ((double)c.X - b.X));
    }

    private static bool Below(Vector2 a, Vector2 b)
    {
        return a.Y < b.Y || (a.Y == b.Y && a.X < b.X);
    }
}
