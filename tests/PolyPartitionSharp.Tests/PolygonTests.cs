using System.Collections;
using System.Numerics;
using static PolyPartitionSharp.Tests.TestHelpers;

namespace PolyPartitionSharp.Tests;

public class PolygonTests
{
    [Fact]
    public void Should_ThrowArgumentNullException_When_VerticesIsNull()
    {
        var ex = Assert.Throws<ArgumentNullException>(() => new Polygon((IEnumerable<Vector2>)null!));
        Assert.Equal("vertices", ex.ParamName);
    }

    [Fact]
    public void Should_ThrowArgumentNullException_When_PointsIsNull()
    {
        var ex = Assert.Throws<ArgumentNullException>(() => new Polygon((IEnumerable<PolygonPoint>)null!));
        Assert.Equal("points", ex.ParamName);
    }

    [Fact]
    public void Should_GiveEveryPointIdZero_When_CreatedFromVertices()
    {
        Vector2[] vertices = [new(0, 0), new(2, 0), new(0, 2)];

        var polygon = new Polygon(vertices);

        Assert.Equal(vertices, polygon.Select(p => p.Position));
        Assert.All(polygon, p => Assert.Equal(0, p.Id));
        Assert.False(polygon.IsHole);
    }

    [Fact]
    public void Should_KeepPositionsAndIds_When_CreatedFromPoints()
    {
        PolygonPoint[] points = [new(new Vector2(0, 0), 5), new(new Vector2(2, 0), 6), new(new Vector2(0, 2), 7)];

        var polygon = new Polygon(points, isHole: true);

        Assert.Equal(points.Select(p => p.Position), polygon.Select(p => p.Position));
        Assert.Equal(new[] { 5, 6, 7 }, polygon.Select(p => p.Id));
        Assert.True(polygon.IsHole);
    }

    [Fact]
    public void Should_CopyInput_When_SourceVertexArrayIsMutatedAfterConstruction()
    {
        Vector2[] vertices = [new(0, 0), new(2, 0), new(0, 2)];
        var polygon = new Polygon(vertices);

        vertices[0] = new Vector2(9, 9);

        Assert.Equal(new Vector2(0, 0), polygon[0].Position);
    }

    [Fact]
    public void Should_CopyInput_When_SourcePointArrayIsMutatedAfterConstruction()
    {
        PolygonPoint[] points = [new(new Vector2(0, 0), 1), new(new Vector2(2, 0), 2), new(new Vector2(0, 2), 3)];
        var polygon = new Polygon(points);

        points[0] = new PolygonPoint(new Vector2(9, 9), 9);

        Assert.Equal(new Vector2(0, 0), polygon[0].Position);
        Assert.Equal(1, polygon[0].Id);
    }

    [Fact]
    public void Should_EnumerateLazySourceOnce_When_CreatedFromVertices()
    {
        int enumerations = 0;
        IEnumerable<Vector2> Source()
        {
            enumerations++;
            yield return new Vector2(0, 0);
            yield return new Vector2(2, 0);
            yield return new Vector2(0, 2);
        }

        var polygon = new Polygon(Source());

        Assert.Equal(1, enumerations);
        Assert.Equal(3, polygon.Count);
        Assert.Equal(new Vector2(0, 2), polygon[2].Position);
    }

    [Fact]
    public void Should_EnumerateLazySourceOnce_When_CreatedFromPoints()
    {
        int enumerations = 0;
        IEnumerable<PolygonPoint> Source()
        {
            enumerations++;
            for (int i = 0; i < 4; i++)
            {
                yield return new PolygonPoint(new Vector2(i, i * i), i);
            }
        }

        var polygon = new Polygon(Source());

        Assert.Equal(1, enumerations);
        Assert.Equal(4, polygon.Count);
        Assert.Equal(new[] { 0, 1, 2, 3 }, polygon.Select(p => p.Id));
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(1, false)]
    [InlineData(2, false)]
    [InlineData(3, true)]
    [InlineData(4, true)]
    public void Should_ReportCountAndIsValid_When_PolygonHasNPoints(int n, bool valid)
    {
        var polygon = new Polygon(Enumerable.Range(0, n).Select(i => new Vector2(i, i * i)));

        Assert.Equal(n, polygon.Count);
        Assert.Equal(valid, polygon.IsValid);
    }

    [Fact]
    public void Should_ReportIsValid_When_PolygonIsDegenerateButHasThreePoints()
    {
        // IsValid only checks the point count.
        var collinear = Poly(0, 0, 1, 1, 2, 2);

        Assert.True(collinear.IsValid);
    }

    [Fact]
    public void Should_ReplacePoint_When_IndexerIsSet()
    {
        Polygon polygon = Shape("Square");

        polygon[1] = new PolygonPoint(new Vector2(3, 0), 42);

        Assert.Equal(new Vector2(3, 0), polygon[1].Position);
        Assert.Equal(42, polygon[1].Id);
        Assert.Equal(new PolygonPoint(new Vector2(3, 0), 42), polygon.ElementAt(1));
        Assert.Equal(4, polygon.Count);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(4)]
    public void Should_ThrowIndexOutOfRangeException_When_IndexerIsOutOfRange(int index)
    {
        Polygon polygon = Shape("Square");

        Assert.Throws<IndexOutOfRangeException>(() => polygon[index]);
        Assert.Throws<IndexOutOfRangeException>(() => { polygon[index] = default; });
    }

    [Fact]
    public void Should_ChangeFlag_When_IsHoleIsSet()
    {
        Polygon polygon = Shape("Square");
        Assert.False(polygon.IsHole);

        polygon.IsHole = true;
        Assert.True(polygon.IsHole);

        polygon.IsHole = false;
        Assert.False(polygon.IsHole);
    }

    [Fact]
    public void Should_ReturnCounterClockwise_When_VerticesAreCounterClockwise()
    {
        Assert.Equal(PolygonOrientation.CounterClockwise, Shape("Square").GetOrientation());
        Assert.Equal(PolygonOrientation.CounterClockwise, Shape("Comb").GetOrientation());
    }

    [Fact]
    public void Should_ReturnClockwise_When_VerticesAreClockwise()
    {
        Assert.Equal(PolygonOrientation.Clockwise, Rect(0, 0, 2, 2, isHole: true).GetOrientation());
        Assert.Equal(PolygonOrientation.Clockwise, new Polygon(Enumerable.Reverse(Shape("Comb"))).GetOrientation());
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public void Should_ReturnNone_When_PolygonHasFewerThanThreePoints(int n)
    {
        var polygon = new Polygon(Enumerable.Range(0, n).Select(i => new Vector2(i + 1, (i * 3) + 2)));

        Assert.Equal(PolygonOrientation.None, polygon.GetOrientation());
    }

    [Fact]
    public void Should_ReturnNone_When_PointsAreCollinear()
    {
        Assert.Equal(PolygonOrientation.None, Poly(0, 0, 1, 1, 2, 2, 3, 3).GetOrientation());
    }

    [Fact]
    public void Should_ReverseOrder_When_SetOrientationDiffersFromCurrent()
    {
        Polygon polygon = Shape("LShape", firstId: 10);

        polygon.SetOrientation(PolygonOrientation.Clockwise);

        Assert.Equal(PolygonOrientation.Clockwise, polygon.GetOrientation());
        Assert.Equal(new[] { 15, 14, 13, 12, 11, 10 }, polygon.Select(p => p.Id));
    }

    [Theory]
    [InlineData(PolygonOrientation.CounterClockwise)]
    [InlineData(PolygonOrientation.Clockwise)]
    public void Should_KeepOrder_When_SetOrientationMatchesCurrent(PolygonOrientation orientation)
    {
        Polygon polygon = Shape("LShape");
        if (orientation == PolygonOrientation.Clockwise)
        {
            polygon.Invert();
        }
        string before = Snapshot([polygon]);

        polygon.SetOrientation(orientation);

        Assert.Equal(before, Snapshot([polygon]));
    }

    [Theory]
    [InlineData(PolygonOrientation.CounterClockwise)]
    [InlineData(PolygonOrientation.Clockwise)]
    [InlineData(PolygonOrientation.None)]
    public void Should_KeepOrder_When_SetOrientationIsCalledOnZeroAreaPolygon(PolygonOrientation orientation)
    {
        Polygon collinear = Poly(0, 0, 1, 1, 3, 3);
        var empty = new Polygon(Array.Empty<Vector2>());
        string before = Snapshot([collinear, empty]);

        collinear.SetOrientation(orientation);
        empty.SetOrientation(orientation);

        Assert.Equal(before, Snapshot([collinear, empty]));
    }

    [Fact]
    public void Should_ReverseOrder_When_SetOrientationIsNoneOnPolygonWithArea()
    {
        // As upstream: None differs from CounterClockwise, so the polygon is inverted.
        Polygon polygon = Shape("Square");

        polygon.SetOrientation(PolygonOrientation.None);

        Assert.Equal(PolygonOrientation.Clockwise, polygon.GetOrientation());
    }

    [Fact]
    public void Should_ReverseOrderAndIds_When_Inverted()
    {
        Polygon polygon = Shape("Triangle", firstId: 7);

        polygon.Invert();

        Assert.Equal(new[] { new Vector2(0, 2), new Vector2(2, 0), new Vector2(0, 0) }, polygon.Select(p => p.Position));
        Assert.Equal(new[] { 9, 8, 7 }, polygon.Select(p => p.Id));

        polygon.Invert();

        Assert.Equal(new[] { 7, 8, 9 }, polygon.Select(p => p.Id));
    }

    [Fact]
    public void Should_DoNothing_When_EmptyPolygonIsInverted()
    {
        var polygon = new Polygon(Array.Empty<PolygonPoint>());

        polygon.Invert();

        Assert.Empty(polygon);
    }

    [Fact]
    public void Should_EnumerateInIndexOrder_When_EnumeratedGenericallyOrNot()
    {
        Polygon polygon = Shape("LShape", firstId: 20);
        var nonGeneric = new List<PolygonPoint>();
        foreach (object point in (IEnumerable)polygon)
        {
            nonGeneric.Add((PolygonPoint)point);
        }

        PolygonPoint[] byIndex = Enumerable.Range(0, polygon.Count).Select(i => polygon[i]).ToArray();

        Assert.Equal(byIndex, polygon.ToArray());
        Assert.Equal(byIndex, nonGeneric);
        Assert.Equal(Enumerable.Range(20, 6), polygon.Select(p => p.Id));
    }

    [Fact]
    public void Should_HaveIdZero_When_PointIsCreatedWithoutId()
    {
        var point = new PolygonPoint(new Vector2(1, 2));

        Assert.Equal(new Vector2(1, 2), point.Position);
        Assert.Equal(0, point.Id);
    }

    [Fact]
    public void Should_HaveZeroPositionAndId_When_PointIsDefault()
    {
        PolygonPoint point = default;

        Assert.Equal(Vector2.Zero, point.Position);
        Assert.Equal(0, point.Id);
    }

    [Fact]
    public void Should_FormatPositionAndId_When_PointToStringIsCalled()
    {
        var position = new Vector2(1.5f, -2);

        Assert.Equal(position.ToString() + " (id 7)", new PolygonPoint(position, 7).ToString());
    }

    [Fact]
    public void Should_KeepPublicNumericValues_When_OrientationIsCastToInt()
    {
        Assert.Equal(-1, (int)PolygonOrientation.Clockwise);
        Assert.Equal(0, (int)PolygonOrientation.None);
        Assert.Equal(1, (int)PolygonOrientation.CounterClockwise);
        Assert.Equal(3, Enum.GetValues(typeof(PolygonOrientation)).Length);
    }
}
