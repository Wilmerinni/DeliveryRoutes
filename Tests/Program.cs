namespace Tests;

internal static class Program
{
    // Public Methods
    public static int Main()
    {
        var tests = new (string Name, Action Run)[]
        {
            ("Workshop city counts and street directions", CityFileTests.WorkshopCity),
            ("Mini city counts and street directions", CityFileTests.MiniCity),
            ("City comments, spacing and decimal distances", CityFileTests.AcceptedFields),
            ("Invalid city rows and line numbers", CityFileTests.InvalidRows),
            ("Empty city file", CityFileTests.EmptyCity),
            ("Workshop and mini package pairs", PackageFileTests.WorkshopPackages),
            ("Unordered tasks, spaces and case-insensitive actions", PackageFileTests.UnorderedTasks),
            ("Invalid package rows and line numbers", PackageFileTests.InvalidRows),
            ("Repeated or missing pickup and delivery", PackageFileTests.InvalidPairs),
            ("Dijkstra minimizes weight and reconstructs the path", ShortestPathsTests.WeightedDetour),
            ("Dijkstra respects asymmetric streets", ShortestPathsTests.AsymmetricStreets),
            ("Dijkstra handles the source and unreachable locations", ShortestPathsTests.UnreachableLocations),
            ("Mini route visits legal streets and serves every package", RoutePlannerTests.MiniRoute),
            ("Workshop route visits legal streets and serves every package", RoutePlannerTests.WorkshopRoute),
            ("Repeated seeds give the same route", RoutePlannerTests.RepeatedSeed),
            ("Route checks reject missing, repeated and out-of-order tasks", RoutePlannerTests.InvalidStops),
            ("Unknown start and unreachable tasks are rejected", RoutePlannerTests.UnreachableTasks),
            ("An empty workload has zero distance", RoutePlannerTests.EmptyWorkload),
            ("Tasks at a shared location are served in one visit", RoutePlannerTests.SharedLocation),
            ("An open route need not return to the start", RoutePlannerTests.OneWayStart),
            ("Console prints the five mini stops with arguments", ConsoleTests.MiniArguments),
            ("Console prints the workshop route from D", ConsoleTests.WorkshopArguments),
            ("Console prompts for inputs and handles end of input", ConsoleTests.InteractiveInput),
            ("Console rejects invalid arguments and files", ConsoleTests.InvalidInput),
            ("Console prints decimal meters and same-location tasks", ConsoleTests.DecimalMeters),
        };

        var failures = 0;
        foreach (var (name, run) in tests)
        {
            try
            {
                run();
                Console.WriteLine($"PASS {name}");
            }
            catch (Exception error)
            {
                failures++;
                Console.Error.WriteLine($"FAIL {name}. {error.Message}");
            }
        }

        Console.WriteLine($"{tests.Length - failures}/{tests.Length} passed.");
        return failures == 0 ? 0 : 1;
    }
}
