using System.Numerics;
using static PolyPartitionSharp.Tests.TestHelpers;

namespace PolyPartitionSharp.Tests;

// Inputs are never mutated, outputs never alias inputs, and every output point is an input point
// with its id, for every Try* method.
public class OutputContractTests
{
    public static TheoryData<string, string> SingleCases
    {
        get
        {
            var data = new TheoryData<string, string>();
            foreach (string method in SingleMethods.Keys)
            {
                foreach (string shape in Shapes.Keys)
                {
                    data.Add(method, shape);
                }
            }
            return data;
        }
    }

    public static TheoryData<string, int> ListCases
    {
        get
        {
            var data = new TheoryData<string, int>();
            foreach (string method in ListMethods.Keys)
            {
                for (int holes = 0; holes <= 2; holes++)
                {
                    data.Add(method, holes);
                }
            }
            return data;
        }
    }

    [Theory]
    [MemberData(nameof(SingleCases))]
    public void Should_KeepInputAndCopyIds_When_SinglePolygonMethodRuns(string method, string shape)
    {
        Polygon polygon = Shape(shape, firstId: 100);
        Polygon[] input = [polygon];
        string before = Snapshot(input);

        bool ok = SingleMethods[method](polygon, out List<Polygon> result);

        // Upstream ConvexPartition_OPT rejects a bare triangle; everything else succeeds.
        Assert.Equal(!(method == "TryConvexPartitionOPT" && shape == "Triangle"), ok);
        AssertContract(input, before, result);
    }

    [Theory]
    [MemberData(nameof(ListCases))]
    public void Should_KeepInputAndCopyIds_When_ListMethodRuns(string method, int holes)
    {
        Polygon[] input = WithHoles(holes);
        string before = Snapshot(input);

        Assert.True(ListMethods[method](input, out List<Polygon> result));

        Assert.All(result, p => Assert.False(p.IsHole));
        AssertContract(input, before, result);
    }

    [Fact]
    public void Should_KeepEveryInputId_When_RemoveHolesAddsBridgeVertices()
    {
        Polygon[] input = WithHoles(2);

        Assert.True(PolyPartition.TryRemoveHoles(input, out List<Polygon> result));

        Polygon merged = Assert.Single(result);
        int[] inputIds = input.SelectMany(p => p).Select(p => p.Id).OrderBy(id => id).ToArray();
        Assert.Equal(inputIds, merged.Select(p => p.Id).Distinct().OrderBy(id => id));
        // Each hole adds two bridge vertices: copies of one hole point and one outer point, ids included.
        Assert.Equal(inputIds.Length + 4, merged.Count);
    }

    // Outer 10x10 square (ids 0..3) with up to two square holes (ids 100.., 200..).
    internal static Polygon[] WithHoles(int holes)
    {
        var input = new List<Polygon> { Rect(0, 0, 10, 10) };
        if (holes >= 1)
        {
            input.Add(Rect(2, 2, 4, 5, isHole: true, firstId: 100));
        }
        if (holes >= 2)
        {
            input.Add(Rect(6, 3, 8, 8, isHole: true, firstId: 200));
        }
        return input.ToArray();
    }

    private static void AssertContract(Polygon[] input, string before, List<Polygon> result)
    {
        Assert.Equal(before, Snapshot(input));

        // Every output point is an input point carrying the same id (input positions are distinct).
        var ids = input.SelectMany(p => p).ToDictionary(p => p.Position, p => p.Id);
        foreach (PolygonPoint point in result.SelectMany(p => p))
        {
            Assert.True(ids.TryGetValue(point.Position, out int id), $"{point} is not an input point");
            Assert.Equal(id, point.Id);
        }

        // Writing to every output polygon leaves the input untouched.
        foreach (Polygon output in result)
        {
            Assert.DoesNotContain(input, p => ReferenceEquals(p, output));
            output.IsHole = !output.IsHole;
            for (int i = 0; i < output.Count; i++)
            {
                output[i] = new PolygonPoint(new Vector2(-1, -1), -1);
            }
            output.Invert();
        }
        Assert.Equal(before, Snapshot(input));
    }
}
