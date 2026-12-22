using System.Numerics;
using static PolyPartitionSharp.Tests.TestHelpers;

namespace PolyPartitionSharp.Tests;

// Argument validation and trivial input for the 10 public Try* methods.
public class ArgumentTests
{
    public static TheoryData<string> SingleNames => SingleMethodNames;

    public static TheoryData<string> ListNames => ListMethodNames;

    // List overloads that do the partitioning themselves (TryRemoveHoles only merges holes).
    public static TheoryData<string> PartitioningListNames => ToTheoryData(ListMethods.Keys.Where(name => name != "TryRemoveHoles"));

    public static TheoryData<string, int> SingleNamesWithTooFewPoints => TooFewPoints(SingleMethods.Keys);

    public static TheoryData<string, int> PartitioningListNamesWithTooFewPoints => TooFewPoints(ListMethods.Keys.Where(name => name != "TryRemoveHoles"));

    [Theory]
    [MemberData(nameof(SingleNames))]
    public void Should_ThrowArgumentNullExceptionNamingPolygon_When_PolygonIsNull(string method)
    {
        var ex = Assert.Throws<ArgumentNullException>(() => SingleMethods[method](null!, out _));

        Assert.Equal("polygon", ex.ParamName);
    }

    [Theory]
    [MemberData(nameof(ListNames))]
    public void Should_ThrowArgumentNullExceptionNamingPolygons_When_ListIsNull(string method)
    {
        var ex = Assert.Throws<ArgumentNullException>(() => ListMethods[method](null!, out _));

        Assert.Equal("polygons", ex.ParamName);
    }

    [Theory]
    [MemberData(nameof(ListNames))]
    public void Should_ThrowArgumentExceptionNamingPolygons_When_ListContainsNull(string method)
    {
        Polygon[] polygons = [Shape("Square"), null!];

        var ex = Assert.Throws<ArgumentException>(() => ListMethods[method](polygons, out _));

        Assert.Equal("polygons", ex.ParamName);
    }

    [Theory]
    [MemberData(nameof(ListNames))]
    public void Should_ReturnTrueWithEmptyResult_When_ListIsEmpty(string method)
    {
        Assert.True(ListMethods[method]([], out List<Polygon> result));

        Assert.Empty(result);
    }

    [Theory]
    [MemberData(nameof(ListNames))]
    public void Should_AcceptLazySequence_When_ListIsNotMaterialized(string method)
    {
        IEnumerable<Polygon> Source()
        {
            yield return Rect(0, 0, 4, 4);
            yield return Rect(1, 1, 3, 3, isHole: true);
        }

        Assert.True(ListMethods[method](Source(), out List<Polygon> result));

        AssertClose(12, TotalArea(result), method);
    }

    [Theory]
    [MemberData(nameof(SingleNamesWithTooFewPoints))]
    public void Should_ReturnFalseWithEmptyResult_When_PolygonHasFewerThanThreePoints(string method, int n)
    {
        Polygon polygon = TooFewPointsPolygon(n);

        Assert.False(SingleMethods[method](polygon, out List<Polygon> result));

        Assert.Empty(result);
    }

    [Theory]
    [MemberData(nameof(PartitioningListNamesWithTooFewPoints))]
    public void Should_ReturnFalse_When_ListHasPolygonWithFewerThanThreePoints(string method, int n)
    {
        Assert.False(ListMethods[method]([TooFewPointsPolygon(n)], out List<Polygon> result));

        Assert.Empty(result);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public void Should_CopyPolygonUnchecked_When_RemoveHolesGetsNoHoles(int n)
    {
        // As upstream: with no holes RemoveHoles copies its input and validates nothing.
        Polygon polygon = TooFewPointsPolygon(n);

        Assert.True(PolyPartition.TryRemoveHoles([polygon], out List<Polygon> result));

        Polygon copy = Assert.Single(result);
        Assert.NotSame(polygon, copy);
        Assert.Equal(Snapshot([polygon]), Snapshot([copy]));
    }

    [Theory]
    [MemberData(nameof(SingleNames))]
    public void Should_ReturnFalse_When_PolygonIsClockwise(string method)
    {
        var square = new Polygon(Enumerable.Reverse(Shape("Square")));
        var lShape = new Polygon(Enumerable.Reverse(Shape("LShape")));

        Assert.False(SingleMethods[method](square, out _));
        Assert.False(SingleMethods[method](lShape, out _));
    }

    [Theory]
    [MemberData(nameof(PartitioningListNames))]
    public void Should_ReturnFalse_When_OuterPolygonInListIsClockwise(string method)
    {
        var square = new Polygon(Enumerable.Reverse(Shape("Square")));
        var outerWithHole = new Polygon(Enumerable.Reverse(Rect(0, 0, 4, 4)));

        Assert.False(ListMethods[method]([square], out _));
        Assert.False(ListMethods[method]([outerWithHole, Rect(1, 1, 3, 3, isHole: true)], out _));
    }

    // Upstream reads point 0 of the empty hole (undefined behavior); the port used to throw IndexOutOfRangeException.
    [Theory]
    [MemberData(nameof(ListNames))]
    public void Should_ReturnFalse_When_HoleHasNoPoints(string method)
    {
        Polygon[] emptyHoleOnly = [Rect(0, 0, 4, 4), new Polygon(Array.Empty<Vector2>(), isHole: true)];
        Polygon[] emptyHoleFirst = [Rect(0, 0, 4, 4), new Polygon(Array.Empty<Vector2>(), isHole: true), Rect(1, 1, 3, 3, isHole: true)];

        Assert.False(ListMethods[method](emptyHoleOnly, out _));
        Assert.False(ListMethods[method](emptyHoleFirst, out _));
    }

    private static TheoryData<string, int> TooFewPoints(IEnumerable<string> methods)
    {
        var data = new TheoryData<string, int>();
        foreach (string method in methods)
        {
            for (int n = 0; n < 3; n++)
            {
                data.Add(method, n);
            }
        }
        return data;
    }

    private static Polygon TooFewPointsPolygon(int n)
    {
        return new Polygon(Enumerable.Range(0, n).Select(i => new PolygonPoint(new Vector2(i, 2 * i), i)));
    }
}
