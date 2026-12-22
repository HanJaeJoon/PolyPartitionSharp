using System.Numerics;
using static PolyPartitionSharp.Tests.TestHelpers;

namespace PolyPartitionSharp.Tests;

public class HoleTests
{
    // List overloads that merge holes with RemoveHoles first.
    public static TheoryData<string> RemoveHolesBasedNames => ToTheoryData(["TryRemoveHoles", "TryTriangulateEC", "TryConvexPartitionHM"]);

    public static TheoryData<string> ListNames => ListMethodNames;

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void Should_ReturnOneCcwPolygonWithTwoExtraPointsPerHole_When_RemovingHoles(int holes)
    {
        Polygon[] input = OutputContractTests.WithHoles(holes);

        Assert.True(PolyPartition.TryRemoveHoles(input, out List<Polygon> result));

        Polygon merged = Assert.Single(result);
        Assert.Equal(input.Sum(p => p.Count) + (2 * holes), merged.Count);
        Assert.False(merged.IsHole);
        Assert.Equal(PolygonOrientation.CounterClockwise, merged.GetOrientation());
        AssertClose(TotalArea(input), Area(merged), "area");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public void Should_ProduceNPlus2HMinus2Triangles_When_TriangulatingWithHoles(int holes)
    {
        Polygon[] input = OutputContractTests.WithHoles(holes);
        int expected = input.Sum(p => p.Count) + (2 * holes) - 2;

        Assert.True(PolyPartition.TryTriangulateEC(input, out List<Polygon> ec));
        Assert.True(PolyPartition.TryTriangulateMONO(input, out List<Polygon> mono));

        AssertTriangulation(input, ec, expected, "EC");
        AssertTriangulation(input, mono, expected, "MONO");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public void Should_ReturnConvexPartsAndMonotonePieces_When_PartitioningWithHoles(int holes)
    {
        Polygon[] input = OutputContractTests.WithHoles(holes);

        Assert.True(PolyPartition.TryConvexPartitionHM(input, out List<Polygon> hm));
        Assert.True(PolyPartition.TryMonotonePartition(input, out List<Polygon> pieces));

        AssertConvexPartition(input, hm, "HM");
        Assert.All(pieces, piece => Assert.True(IsYMonotone(piece)));
        AssertClose(TotalArea(input), TotalArea(pieces), "monotone pieces area");
    }

    [Theory]
    [MemberData(nameof(ListNames))]
    public void Should_GiveSameResultShape_When_HoleIsListedBeforeOuter(string method)
    {
        Polygon outer = Rect(0, 0, 4, 4);
        Polygon hole = Rect(1, 1, 3, 3, isHole: true);

        Assert.True(ListMethods[method]([outer, hole], out List<Polygon> outerFirst));
        Assert.True(ListMethods[method]([hole, outer], out List<Polygon> holeFirst));

        Assert.Equal(outerFirst.Count, holeFirst.Count);
        Assert.Equal(outerFirst.Sum(p => p.Count), holeFirst.Sum(p => p.Count));
        AssertClose(12, TotalArea(holeFirst), method);
    }

    [Theory]
    [MemberData(nameof(ListNames))]
    public void Should_ReturnFalse_When_HoleHasNoOuterPolygon(string method)
    {
        Assert.False(ListMethods[method]([Rect(1, 1, 3, 3, isHole: true)], out _));
    }

    [Theory]
    [MemberData(nameof(RemoveHolesBasedNames))]
    public void Should_ReturnFalse_When_HoleIsOutsideOuter(string method)
    {
        Polygon outer = Rect(0, 0, 4, 4);

        Assert.False(ListMethods[method]([outer, Rect(10, 1, 12, 3, isHole: true)], out _));
        Assert.False(ListMethods[method]([outer, Rect(-6, 1, -4, 3, isHole: true)], out _));
        Assert.False(ListMethods[method]([outer, Rect(1, 10, 3, 12, isHole: true)], out _));
        Assert.False(ListMethods[method]([outer, Rect(1, -12, 3, -10, isHole: true)], out _));
    }

    [Fact]
    public void Should_KeepIslandInsideHole_When_OuterPolygonIsNestedInHole()
    {
        // 10x10 outer, 6x6 hole, 2x2 island inside the hole: 100 - 36 + 4 = 68.
        Polygon[] input = [Rect(0, 0, 10, 10), Rect(2, 2, 8, 8, isHole: true), Rect(4, 4, 6, 6)];

        Assert.True(PolyPartition.TryRemoveHoles(input, out List<Polygon> merged));
        Assert.True(PolyPartition.TryTriangulateEC(input, out List<Polygon> ec));
        Assert.True(PolyPartition.TryTriangulateMONO(input, out List<Polygon> mono));
        Assert.True(PolyPartition.TryConvexPartitionHM(input, out List<Polygon> hm));
        Assert.True(PolyPartition.TryMonotonePartition(input, out List<Polygon> pieces));

        Assert.Equal(2, merged.Count);
        AssertClose(68, TotalArea(merged), "merged area");
        // n + 2h - 2c triangles for c outer polygons: 12 + 2 - 4.
        AssertTriangulation(input, ec, 10, "EC");
        AssertTriangulation(input, mono, 10, "MONO");
        AssertConvexPartition(input, hm, "HM");
        AssertClose(68, TotalArea(pieces), "monotone pieces area");
    }

    [Fact]
    public void Should_MergeEachHoleIntoItsOwnOuter_When_ListHasTwoOutersWithHoles()
    {
        Polygon[] input =
        [
            Rect(0, 0, 4, 4),
            Rect(1, 1, 3, 3, isHole: true),
            Rect(10, 0, 14, 4),
            Rect(11, 1, 13, 3, isHole: true),
        ];

        Assert.True(PolyPartition.TryRemoveHoles(input, out List<Polygon> merged));
        Assert.True(PolyPartition.TryTriangulateEC(input, out List<Polygon> ec));
        Assert.True(PolyPartition.TryTriangulateMONO(input, out List<Polygon> mono));
        Assert.True(PolyPartition.TryConvexPartitionHM(input, out List<Polygon> hm));

        Assert.Equal(2, merged.Count);
        Assert.All(merged, p => Assert.Equal(10, p.Count));
        Assert.All(merged, p => AssertClose(12, Area(p), "merged area"));
        AssertTriangulation(input, ec, 16, "EC");
        AssertTriangulation(input, mono, 16, "MONO");
        AssertConvexPartition(input, hm, "HM");
    }

    [Fact]
    public void Should_WorkAsDocumented_When_RunningReadmeUsageExample()
    {
        var outer = new Polygon([new Vector2(0, 0), new Vector2(4, 0), new Vector2(4, 4), new Vector2(0, 4)]);
        var hole = new Polygon([new Vector2(1, 1), new Vector2(1, 3), new Vector2(3, 3), new Vector2(3, 1)], isHole: true);

        Assert.True(PolyPartition.TryTriangulateEC([outer, hole], out List<Polygon> triangles));

        AssertTriangulation([outer, hole], triangles, 8, "README usage");
    }

    [Fact]
    public void Should_ProduceValidIndexBuffer_When_RunningReadmeIndexBufferExample()
    {
        Vector2[] vertices = [new(0, 0), new(4, 0), new(4, 4), new(0, 4), new(1, 1), new(1, 3), new(3, 3), new(3, 1)];
        var outer = new Polygon(Enumerable.Range(0, 4).Select(i => new PolygonPoint(vertices[i], i)));
        var hole = new Polygon(Enumerable.Range(4, 4).Select(i => new PolygonPoint(vertices[i], i)), isHole: true);

        Assert.True(PolyPartition.TryTriangulateEC([outer, hole], out List<Polygon> triangles));
        int[] indices = triangles.SelectMany(t => t.Select(p => p.Id)).ToArray();

        Assert.Equal(24, indices.Length);
        Assert.All(indices, i => Assert.InRange(i, 0, vertices.Length - 1));
        Assert.Equal(Enumerable.Range(0, 8), indices.Distinct().OrderBy(i => i));
        double area = 0;
        for (int t = 0; t < indices.Length; t += 3)
        {
            Vector2 a = vertices[indices[t]], b = vertices[indices[t + 1]], c = vertices[indices[t + 2]];
            double twice = (((double)b.X - a.X) * ((double)c.Y - a.Y)) - (((double)b.Y - a.Y) * ((double)c.X - a.X));
            Assert.True(twice > 0, "index buffer triangle is not CCW");
            area += twice / 2;
        }
        AssertClose(12, area, "index buffer area");
    }
}
