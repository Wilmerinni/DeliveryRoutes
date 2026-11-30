using Backend;

namespace Tests;

internal static class RoutePlannerTests
{
    // Public Methods
    public static void MiniRoute()
    {
        var meters = VerifyRoute("city_mini.txt", "packages_mini.txt", "A");
        TestAssert.Equal(2440m, meters);
        Console.WriteLine($"     Mini distance {meters} m.");
    }

    public static void WorkshopRoute()
    {
        var meters = VerifyRoute("city.txt", "packages.txt", "D");
        TestAssert.True(meters <= 30380m, "The route must match or beat the workshop reference.");
        Console.WriteLine($"     Workshop distance {meters} m.");
    }

    public static void RepeatedSeed()
    {
        var graph = CityFile.Load(TestData.PathFor("city.txt")).Graph;
        var packages = PackageFile.Load(TestData.PathFor("packages.txt"), graph);
        var planner = new RoutePlanner(graph, packages, "D");
        var first = planner.Plan(seed: 42);
        var second = planner.Plan(seed: 42);
        TestAssert.SequenceEqual(first, second);
    }

    public static void InvalidStops()
    {
        var city = CityFile.Load(TestData.PathFor("city_mini.txt")).Graph;
        var planner = new RoutePlanner(city, new[] { new Package(7, "A", "E") }, "A");
        var pickup = new Stop("A", StopKind.Pickup, 7);
        var delivery = new Stop("E", StopKind.Delivery, 7);

        TestAssert.True(planner.IsValid(new[] { pickup, delivery }), "The correct pair is valid.");
        TestAssert.True(!planner.IsValid(new[] { delivery, pickup }), "Delivery cannot come first.");
        TestAssert.True(!planner.IsValid(new[] { pickup }), "Delivery is required.");
        TestAssert.True(!planner.IsValid(new[] { pickup, pickup }), "Repeated pickups are invalid.");
        TestAssert.True(!planner.IsValid(new[] { pickup, delivery with { Location = "B" } }), "Incorrect location.");
        TestAssert.True(!planner.IsValid(new[] { pickup, delivery with { PackageId = 8 } }), "Unknown package.");
    }

    public static void UnreachableTasks()
    {
        var graph = new Graph<string>();
        graph.AddEdge("A", "B", 10);
        graph.AddEdge("C", "A", 20);

        TestAssert.Throws<FormatException>(
            () => new RoutePlanner(graph, Array.Empty<Package>(), "a"), "posición inicial", "«a»");
        TestAssert.Throws<FormatException>(
            () => new RoutePlanner(graph, new[] { new Package(1, "A", "Z") }, "A"), "«Z»", "no existe");
        TestAssert.Throws<FormatException>(
            () => new RoutePlanner(graph, new[] { new Package(1, "B", "C") }, "A"), "de «A» a «C»");
        TestAssert.Throws<FormatException>(
            () => new RoutePlanner(graph, new[] { new Package(1, "A", "B") }, "A"), "de «B» a «A»");
    }

    public static void EmptyWorkload()
    {
        var city = CityFile.Load(TestData.PathFor("city_mini.txt")).Graph;
        TestData.WithFile("# no tasks\n\n", path =>
        {
            var packages = PackageFile.Load(path, city);
            var planner = new RoutePlanner(city, packages, "A");
            var route = planner.Plan();
            TestAssert.Equal(0, route.Count);
            TestAssert.True(planner.IsValid(route), "There are no pending packages.");
            TestAssert.Equal(0m, planner.TotalDistance(route));
        });
    }

    public static void SharedLocation()
    {
        var graph = new Graph<string>();
        graph.AddEdge("A", "B", 10);
        graph.AddEdge("B", "A", 10);
        graph.AddEdge("B", "C", 10);
        graph.AddEdge("C", "B", 10);

        var packages = new[]
        {
            new Package(1, "A", "B"),
            new Package(2, "B", "B"),
            new Package(3, "B", "C"),
            new Package(4, "A", "C"),
        };
        var planner = new RoutePlanner(graph, packages, "A");
        var route = planner.Plan();
        var expected = new[]
        {
            new Stop("A", StopKind.Pickup, 1),
            new Stop("A", StopKind.Pickup, 4),
            new Stop("B", StopKind.Delivery, 1),
            new Stop("B", StopKind.Pickup, 2),
            new Stop("B", StopKind.Pickup, 3),
            new Stop("B", StopKind.Delivery, 2),
            new Stop("C", StopKind.Delivery, 3),
            new Stop("C", StopKind.Delivery, 4),
        };

        TestAssert.SequenceEqual(expected, route);
        TestAssert.Equal(20m, planner.TotalDistance(route));
    }

    public static void OneWayStart()
    {
        var graph = new Graph<string>();
        graph.AddEdge("A", "B", 30);
        var planner = new RoutePlanner(graph, new[] { new Package(1, "B", "B") }, "A");
        var route = planner.Plan();
        TestAssert.Equal("B", route[^1].Location);
        TestAssert.Equal(30m, planner.TotalDistance(route));
    }

    // Private Methods
    private static decimal VerifyRoute(string cityFile, string packageFile, string start)
    {
        var graph = CityFile.Load(TestData.PathFor(cityFile)).Graph;
        var packages = PackageFile.Load(TestData.PathFor(packageFile), graph);
        var packagesById = packages.ToDictionary(package => package.Id);
        var planner = new RoutePlanner(graph, packages, start);
        var route = planner.Plan();

        var pickedUp = new HashSet<int>();
        var delivered = new HashSet<int>();
        var totalMeters = 0m;
        var current = start;
        foreach (var stop in route)
        {
            var package = packagesById[stop.PackageId];
            if (stop.Kind == StopKind.Pickup)
            {
                TestAssert.Equal(package.Pickup, stop.Location);
                TestAssert.True(pickedUp.Add(package.Id), $"Pickup {package.Id} was repeated.");
            }
            else
            {
                TestAssert.Equal(StopKind.Delivery, stop.Kind);
                TestAssert.Equal(package.Delivery, stop.Location);
                TestAssert.True(pickedUp.Contains(package.Id), $"Package {package.Id} was delivered before pickup.");
                TestAssert.True(delivered.Add(package.Id), $"Delivery {package.Id} was repeated.");
            }

            var path = planner.PathBetween(current, stop.Location);
            TestAssert.Equal(current, path[0]);
            TestAssert.Equal(stop.Location, path[^1]);
            var legMeters = 0m;
            for (var i = 1; i < path.Count; i++)
            {
                var next = path[i];
                var edge = graph.EdgesFrom(path[i - 1]).SingleOrDefault(edge => edge.To == next);
                TestAssert.True(edge.Meters > 0, $"Forbidden or missing street {path[i - 1]} -> {next}.");
                legMeters += edge.Meters;
            }
            TestAssert.Equal(planner.DistanceBetween(current, stop.Location), legMeters);
            totalMeters += legMeters;
            current = stop.Location;
        }

        TestAssert.Equal(packages.Count, pickedUp.Count);
        TestAssert.Equal(packages.Count, delivered.Count);
        TestAssert.True(planner.IsValid(route), "The planner must also accept the route.");
        TestAssert.Equal(planner.TotalDistance(route), totalMeters);
        return totalMeters;
    }
}
