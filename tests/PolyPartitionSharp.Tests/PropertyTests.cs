using static PolyPartitionSharp.Tests.TestHelpers;

namespace PolyPartitionSharp.Tests;

// Deterministic randomized checks on star-shaped simple polygons (fixed seed), plus the same
// properties on the named shapes.
public class PropertyTests
{
    private const int CorpusSize = 300;

    private static readonly List<Polygon> Corpus = BuildCorpus(20261222, withHole: false);

    private static readonly List<Polygon> CorpusWithHole = BuildCorpus(4242, withHole: true);

    public static TheoryData<string> ShapeCases => ShapeNames;

    [Fact]
    public void Should_ReturnNMinus2CcwTrianglesWithSameArea_When_RandomStarPolygonIsTriangulated()
    {
        for (int c = 0; c < Corpus.Count; c++)
        {
            Polygon polygon = Corpus[c];
            Polygon[] input = [polygon];
            string context = $"case {c}";

            Assert.True(PolyPartition.TryTriangulateEC(polygon, out List<Polygon> ec), context + " EC");
            Assert.True(PolyPartition.TryTriangulateOPT(polygon, out List<Polygon> opt), context + " OPT");

            AssertTriangulation(input, ec, polygon.Count - 2, context + " EC");
            AssertTriangulation(input, opt, polygon.Count - 2, context + " OPT");
        }
    }

    [Fact]
    public void Should_ReturnValidTrianglesOrFailOnlyThroughDefectB_When_RandomStarPolygonIsTriangulatedByMONO()
    {
        // Known limitation B also hits a few hole-free polygons (see KnownLimitationTests): the monotone
        // partition has a non-monotone piece and MONO returns false. MONO must never return true with
        // invalid triangles, and must not fail for any other reason.
        int failures = 0;
        for (int c = 0; c < Corpus.Count; c++)
        {
            Polygon[] input = [Corpus[c]];
            if (PolyPartition.TryTriangulateMONO(Corpus[c], out List<Polygon> mono))
            {
                AssertTriangulation(input, mono, Corpus[c].Count - 2, $"case {c} MONO");
                continue;
            }
            failures++;
            Assert.True(PolyPartition.TryMonotonePartition(input, out List<Polygon> pieces), $"case {c}");
            Assert.False(pieces.All(IsYMonotone), $"case {c}: MONO failed although every monotone piece is valid");
        }

        Assert.True(failures <= CorpusSize / 50, $"MONO failed on {failures} of {CorpusSize} polygons");
    }

    [Fact]
    public void Should_ReturnConvexCcwPartsWithSameArea_When_RandomStarPolygonIsPartitionedByHM()
    {
        for (int c = 0; c < Corpus.Count; c++)
        {
            Assert.True(PolyPartition.TryConvexPartitionHM(Corpus[c], out List<Polygon> hm), $"case {c}");

            AssertConvexPartition([Corpus[c]], hm, $"case {c}");
        }
    }

    [Fact]
    public void Should_NotBeLongerThanEC_When_RandomStarPolygonIsTriangulatedByOPT()
    {
        for (int c = 0; c < Corpus.Count; c++)
        {
            Assert.True(PolyPartition.TryTriangulateEC(Corpus[c], out List<Polygon> ec));
            Assert.True(PolyPartition.TryTriangulateOPT(Corpus[c], out List<Polygon> opt));

            double ecLength = EdgeLength(ec), optLength = EdgeLength(opt);
            Assert.True(optLength <= ecLength * (1 + 1e-9), $"case {c}: OPT {optLength} > EC {ecLength}");
        }
    }

    [Fact]
    public void Should_UseNoMorePartsThanHM_When_ConvexPartitionOPTPartsAreConvex()
    {
        int checkedCases = 0;
        for (int c = 0; c < Corpus.Count; c++)
        {
            Assert.True(PolyPartition.TryConvexPartitionHM(Corpus[c], out List<Polygon> hm));
            if (!PolyPartition.TryConvexPartitionOPT(Corpus[c], out List<Polygon> opt))
            {
                continue;
            }

            AssertClose(Area(Corpus[c]), TotalArea(opt), $"case {c} OPT area");
            // Known limitation A: OPT can return a non-convex part; the comparison only holds otherwise.
            if (!opt.All(IsConvexCcw))
            {
                continue;
            }
            checkedCases++;
            Assert.True(opt.Count <= hm.Count, $"case {c}: OPT {opt.Count} parts, HM {hm.Count}");
        }

        Assert.True(checkedCases > CorpusSize * 3 / 4, $"only {checkedCases} cases with a valid OPT partition");
    }

    [Fact]
    public void Should_ReturnYMonotonePiecesWithSameArea_When_RandomStarPolygonIsMonotonePartitioned()
    {
        int defectB = 0;
        for (int c = 0; c < Corpus.Count; c++)
        {
            Assert.True(PolyPartition.TryMonotonePartition([Corpus[c]], out List<Polygon> pieces), $"case {c}");

            AssertClose(Area(Corpus[c]), TotalArea(pieces), $"case {c} area");
            if (pieces.All(IsYMonotone))
            {
                Assert.True(pieces.All(p => Area(p) > 0), $"case {c}: a piece is not CCW");
                continue;
            }
            // Known limitation B (also without holes): the invalid piece makes MONO fail.
            defectB++;
            Assert.False(PolyPartition.TryTriangulateMONO(Corpus[c], out _), $"case {c}: MONO accepted a non-monotone piece");
        }

        Assert.True(defectB <= CorpusSize / 50, $"{defectB} of {CorpusSize} polygons hit defect B");
    }

    [Fact]
    public void Should_TriangulateAndPartitionAroundHole_When_RandomStarPolygonHasStarHole()
    {
        for (int c = 0; c < CorpusWithHole.Count; c += 2)
        {
            Polygon[] input = [CorpusWithHole[c], CorpusWithHole[c + 1]];
            int expected = input.Sum(p => p.Count);
            string context = $"case {c / 2}";

            Assert.True(PolyPartition.TryTriangulateEC(input, out List<Polygon> ec), context + " EC");
            Assert.True(PolyPartition.TryConvexPartitionHM(input, out List<Polygon> hm), context + " HM");

            // n + 2h - 2 with h = 1.
            AssertTriangulation(input, ec, expected, context + " EC");
            AssertConvexPartition(input, hm, context + " HM");
        }
    }

    [Theory]
    [MemberData(nameof(ShapeCases))]
    public void Should_SatisfyPartitionProperties_When_NamedShapeIsPartitioned(string shape)
    {
        Polygon polygon = Shape(shape);
        Polygon[] input = [polygon];

        Assert.True(PolyPartition.TryConvexPartitionHM(polygon, out List<Polygon> hm));
        Assert.True(PolyPartition.TryMonotonePartition(input, out List<Polygon> pieces));
        Assert.True(PolyPartition.TryTriangulateEC(polygon, out List<Polygon> ec));
        Assert.True(PolyPartition.TryTriangulateOPT(polygon, out List<Polygon> opt));

        AssertConvexPartition(input, hm, "HM");
        Assert.All(pieces, piece => Assert.True(IsYMonotone(piece)));
        AssertClose(Area(polygon), TotalArea(pieces), "monotone pieces area");
        Assert.True(EdgeLength(opt) <= EdgeLength(ec) * (1 + 1e-9));
        if (PolyPartition.TryConvexPartitionOPT(polygon, out List<Polygon> optParts))
        {
            AssertConvexPartition(input, optParts, "ConvexPartitionOPT");
            Assert.True(optParts.Count <= hm.Count);
        }
    }

    [Fact]
    public void Should_SplitIntoSeveralMonotonePieces_When_ShapeHasSplitAndMergeVertices()
    {
        // Guards the monotone property checks above against a partition that returns the input unsplit.
        foreach (string shape in new[] { "UShape", "ArchShape", "Comb" })
        {
            Assert.True(PolyPartition.TryMonotonePartition([Shape(shape)], out List<Polygon> pieces));
            Assert.True(pieces.Count > 1, shape);
            Assert.False(IsYMonotone(Shape(shape)), shape);
        }
    }

    // Outer polygons have radius 50..100 and n >= 8, so they contain the disk of radius ~41 around
    // the origin; holes stay within radius 15 of it.
    private static List<Polygon> BuildCorpus(int seed, bool withHole)
    {
        var random = new Random(seed);
        var corpus = new List<Polygon>();
        for (int c = 0; c < CorpusSize; c++)
        {
            if (withHole)
            {
                corpus.Add(Star(random, random.Next(8, 21), 0, 0, 50, 100));
                corpus.Add(Star(random, random.Next(4, 9), 0, 0, 5, 15, clockwise: true, firstId: 100));
                c++;
            }
            else
            {
                corpus.Add(Star(random, random.Next(4, 25), 0, 0, 20, 100));
            }
        }
        return corpus;
    }
}
