using Backend;

namespace Tests;

internal static class ShortestPathsTests
{
    // Public members
    public static void WeightedDetour()
    {
        var graph = new Graph<string>();
        graph.AddEdge("A", "B", 100);
        graph.AddEdge("A", "C", 1.5m);
        graph.AddEdge("C", "B", 2.5m);
        graph.AddEdge("C", "D", 20);
        graph.AddEdge("B", "D", 5);

        var paths = ShortestPaths<string>.From(graph, "A");
        TestAssert.Equal(4m, paths.DistanceTo("B"));
        TestAssert.Equal(9m, paths.DistanceTo("D"));
        TestAssert.SequenceEqual(new[] { "A", "C", "B", "D" }, paths.PathTo("D"));
    }

    public static void AsymmetricStreets()
    {
        var graph = CityFile.Load(TestData.PathFor("city.txt")).Graph;
        var forward = ShortestPaths<string>.From(graph, "AQ");
        var reverse = ShortestPaths<string>.From(graph, "BS");
        TestAssert.Equal(250m, forward.DistanceTo("BS"));
        TestAssert.SequenceEqual(new[] { "AQ", "BS" }, forward.PathTo("BS"));
        TestAssert.Equal(1630m, reverse.DistanceTo("AQ"));

        var path = reverse.PathTo("AQ");
        var meters = 0m;
        for (var i = 1; i < path.Count; i++)
        {
            meters += graph.EdgesFrom(path[i - 1]).Single(edge => edge.To == path[i]).Meters;
        }
        TestAssert.Equal(1630m, meters);
    }

    public static void UnreachableLocations()
    {
        var graph = new Graph<string>();
        graph.AddEdge("A", "B", 25);
        var paths = ShortestPaths<string>.From(graph, "B");

        TestAssert.Equal(0m, paths.DistanceTo("B"));
        TestAssert.SequenceEqual(new[] { "B" }, paths.PathTo("B"));
        TestAssert.True(!paths.TryGetDistance("A", out _), "B cannot reach A.");
        TestAssert.Equal(0, paths.PathTo("A").Count);
        TestAssert.Throws<ArgumentException>(() => ShortestPaths<string>.From(graph, "Z"), "no existe");
    }
}
