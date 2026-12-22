using System.Numerics;
using static PolyPartitionSharp.Tests.TestHelpers;

namespace PolyPartitionSharp.Tests;

// Pins upstream behavior the port reproduces on purpose (README "Known limitations (inherited from
// upstream)" A, B, C, and documented rejections). These tests assert the current, upstream-faithful
// output; a fix that deviates from upstream is expected to change them.
public class KnownLimitationTests
{
    [Fact]
    public void Should_ReturnNonConvexPart_When_ConvexPartitionOPTHitsUpstreamDefectA()
    {
        // 21-vertex polygon from docs/dogfooding/round1.md, defect A.
        Polygon polygon = Poly(8, 1, 6, 3, 6, 5, 5, 8, 2, 8, 0, 5, -2, 6, -5, 8, -6, 5, -8, 3, -9, 1, -8, -2, -7, -4,
            -6, -6, -4, -9, -2, -10, 2, -9, 3, -9, 6, -6, 7, -4, 6, -1);
        Assert.Equal(PolygonOrientation.CounterClockwise, polygon.GetOrientation());

        Assert.True(PolyPartition.TryConvexPartitionOPT(polygon, out List<Polygon> parts));

        Assert.Equal(5, parts.Count);
        AssertClose(Area(polygon), TotalArea(parts), "area");
        Polygon nonConvex = Assert.Single(parts, p => !IsConvexCcw(p));
        Assert.Equal(new[] { new Vector2(2, 8), new Vector2(0, 5), new Vector2(-2, 6), new Vector2(6, -1) }, nonConvex.Select(p => p.Position));

        // The README workaround: HM gives convex parts for the same input.
        Assert.True(PolyPartition.TryConvexPartitionHM(polygon, out List<Polygon> hm));
        AssertConvexPartition([polygon], hm, "HM");
    }

    [Fact]
    public void Should_ReturnNonMonotonePiece_When_MonotonePartitionWithHoleHitsUpstreamDefectB()
    {
        // Found by a seeded search over star polygons with one star hole (12 + 4 vertices).
        Polygon outer = Poly(92.7f, 35.3f, 52.7f, 79.1f, -2.5f, 77.9f, -20.8f, 54.1f, -48.1f, 26.9f, -87.3f, 1.6f,
            -74.7f, -31.7f, -34.2f, -71.0f, -4.7f, -58.5f, 29.2f, -60.8f, 73.1f, -60.8f, 91.5f, 2.1f);
        Polygon hole = Poly([-2.0f, -9.7f, -4.2f, 3.0f, 1.1f, 12.2f, 9.5f, -2.1f], isHole: true, firstId: 100);
        Polygon[] input = [outer, hole];
        Assert.Equal(PolygonOrientation.CounterClockwise, outer.GetOrientation());
        Assert.Equal(PolygonOrientation.Clockwise, hole.GetOrientation());

        Assert.True(PolyPartition.TryMonotonePartition(input, out List<Polygon> pieces));

        // Areas still add up, but a piece revisits a vertex and is not monotone.
        AssertClose(TotalArea(input), TotalArea(pieces), "area");
        Polygon bad = Assert.Single(pieces, p => !IsYMonotone(p));
        Assert.Contains(bad.GroupBy(p => p.Position), g => g.Count() == 3);
        Assert.False(PolyPartition.TryTriangulateMONO(input, out _));

        // The README workaround: EC triangulates the same input.
        Assert.True(PolyPartition.TryTriangulateEC(input, out List<Polygon> ec));
        AssertTriangulation(input, ec, 16, "EC");
    }

    [Fact]
    public void Should_ReturnNonMonotonePiece_When_MonotonePartitionWithoutHolesHitsUpstreamDefectB()
    {
        // The README scopes defect B to polygons with holes, but a simple hole-free star polygon hits it
        // too: after the regular vertex (-23,-2) gets a diagonal to the merge vertex (-11,17), the split
        // vertex (-5,-19) is joined to the wrong copy of (-23,-2). Upstream has the same code
        // (helpers[vindex2] = vindex in the regular-vertex case).
        Polygon polygon = Poly(53, 47, 16, 38, -11, 87, -11, 17, -58, 26, -23, -2, -29, -27, -5, -19, 4, -42, 50, -64, 82, -45, 78, 18);
        Polygon[] input = [polygon];
        Assert.Equal(PolygonOrientation.CounterClockwise, polygon.GetOrientation());

        Assert.True(PolyPartition.TryMonotonePartition(input, out List<Polygon> pieces));

        AssertClose(Area(polygon), TotalArea(pieces), "area");
        Polygon bad = Assert.Single(pieces, p => !IsYMonotone(p));
        Assert.Contains(bad.GroupBy(p => p.Position), g => g.Count() == 3);
        Assert.False(PolyPartition.TryTriangulateMONO(polygon, out _));
        Assert.False(PolyPartition.TryTriangulateMONO(input, out _));

        // EC, OPT and HM handle the same polygon.
        Assert.True(PolyPartition.TryTriangulateEC(polygon, out List<Polygon> ec));
        AssertTriangulation(input, ec, 10, "EC");
        Assert.True(PolyPartition.TryTriangulateOPT(polygon, out List<Polygon> opt));
        AssertTriangulation(input, opt, 10, "OPT");
        Assert.True(PolyPartition.TryConvexPartitionHM(polygon, out List<Polygon> hm));
        AssertConvexPartition(input, hm, "HM");
    }

    [Fact]
    public void Should_FillCounterClockwiseHole_When_MONOGetsHoleWithWrongWindingUpstreamDefectC()
    {
        Polygon outer = Rect(0, 0, 4, 4);
        Polygon hole = Rect(1, 1, 3, 3);
        hole.IsHole = true;
        Polygon[] input = [outer, hole];

        Assert.True(PolyPartition.TryTriangulateMONO(input, out List<Polygon> mono));
        Assert.True(PolyPartition.TryMonotonePartition(input, out List<Polygon> pieces));

        // 16 + 4: the hole is triangulated as a second solid polygon on top of the outer.
        AssertClose(20, TotalArea(mono), "MONO area");
        AssertClose(20, TotalArea(pieces), "MonotonePartition area");
        Assert.False(PolyPartition.TryTriangulateEC(input, out _));
        Assert.False(PolyPartition.TryConvexPartitionHM(input, out _));
    }

    [Fact]
    public void Should_MergeCounterClockwiseHoleWithoutCheck_When_RemoveHolesGetsHoleWithWrongWindingUpstreamDefectC()
    {
        // RemoveHoles does not check winding either: it succeeds and the merged polygon covers 16 + 4.
        // EC and HM then fail on that polygon.
        Polygon hole = Rect(1, 1, 3, 3);
        hole.IsHole = true;

        Assert.True(PolyPartition.TryRemoveHoles([Rect(0, 0, 4, 4), hole], out List<Polygon> merged));

        AssertClose(20, Area(Assert.Single(merged)), "merged area");
    }

    [Fact]
    public void Should_CutHoleOut_When_HoleIsOrientedClockwiseBeforeMONO()
    {
        // The README workaround for defect C.
        Polygon hole = Rect(1, 1, 3, 3);
        hole.IsHole = true;
        hole.SetOrientation(PolygonOrientation.Clockwise);
        Polygon[] input = [Rect(0, 0, 4, 4), hole];

        Assert.True(PolyPartition.TryTriangulateMONO(input, out List<Polygon> mono));

        AssertTriangulation(input, mono, 8, "MONO");
        AssertClose(12, TotalArea(mono), "MONO area");
    }

    [Fact]
    public void Should_ReturnClockwiseTriangleAsIs_When_TriangleHasWrongWinding()
    {
        // The upstream n == 3 shortcut skips the winding check that rejects larger clockwise polygons.
        Polygon triangle = Poly(0, 0, 0, 2, 2, 0);

        Assert.True(PolyPartition.TryTriangulateEC(triangle, out List<Polygon> ec));
        Assert.True(PolyPartition.TryTriangulateOPT(triangle, out List<Polygon> opt));
        Assert.True(PolyPartition.TryConvexPartitionHM(triangle, out List<Polygon> hm));

        Assert.All(new[] { ec, opt, hm }, r => Assert.Equal(PolygonOrientation.Clockwise, Assert.Single(r).GetOrientation()));
    }

    [Fact]
    public void Should_ReturnTrue_When_MONOGetsHoleToTheRightOfOuter()
    {
        // EC and HM reject a hole outside its outer polygon; MONO does not when the hole lies to the right.
        Polygon[] input = [Rect(0, 0, 4, 4), Rect(10, 1, 12, 3, isHole: true)];

        Assert.True(PolyPartition.TryTriangulateMONO(input, out _));
        Assert.True(PolyPartition.TryMonotonePartition(input, out _));
        Assert.False(PolyPartition.TryTriangulateEC(input, out _));
        Assert.False(PolyPartition.TryConvexPartitionHM(input, out _));
    }

    [Fact]
    public void Should_ReturnFalse_When_ConvexPartitionOPTGetsBareTriangle()
    {
        Assert.False(PolyPartition.TryConvexPartitionOPT(Shape("Triangle"), out List<Polygon> parts));

        Assert.Empty(parts);
    }

    [Fact]
    public void Should_ReturnFalse_When_ConvexPartitionOPTGetsCollinearVertex()
    {
        // Square with an extra vertex at the middle of its bottom edge. The other algorithms accept it.
        Polygon polygon = Poly(0, 0, 1, 0, 2, 0, 2, 2, 0, 2);

        Assert.False(PolyPartition.TryConvexPartitionOPT(polygon, out _));
        Assert.True(PolyPartition.TryConvexPartitionHM(polygon, out List<Polygon> hm));
        AssertConvexPartition([polygon], hm, "HM");
        Assert.True(PolyPartition.TryTriangulateEC(polygon, out List<Polygon> ec));
        AssertTriangulation([polygon], ec, 3, "EC");
    }
}
