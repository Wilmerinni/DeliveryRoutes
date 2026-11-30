using Backend;

namespace Frontend;

internal static class RoutePrinter
{
    // Public Methods
    public static void Print(
        TextWriter output, CityMap city, int packageCount, string start,
        RoutePlanner planner, IReadOnlyList<Stop> route)
    {
        output.WriteLine($"Posición inicial: {start}");
        output.WriteLine($"Paquetes: {packageCount} Ubicaciones: {city.Graph.Locations.Count} "
            + $"Calles: {city.StreetCount} ({city.OneWayStreetCount} de un solo sentido)");

        var current = start;
        var number = 0;
        var first = 0;
        while (first < route.Count)
        {
            var location = route[first].Location;
            var end = first + 1;
            while (end < route.Count && route[end].Location == location)
            {
                end++;
            }

            var tasks = DescribeTasks(route, first, end);
            number++;
            if (location == current)
            {
                output.WriteLine($"{number}. En {location}: {tasks}.");
            }
            else
            {
                var meters = FormattableString.Invariant(
                    $"{planner.DistanceBetween(current, location):0.############################}");
                output.WriteLine($"{number}. Ir de {current} a {location} ({meters} m): {tasks}.");
                var path = string.Join(" -> ", planner.PathBetween(current, location));
                output.WriteLine($"   Camino: {path}");
            }

            current = location;
            first = end;
        }

        output.WriteLine("Todos los paquetes fueron recogidos y entregados.");
        var kilometers = planner.TotalDistance(route) / 1000m;
        output.WriteLine(FormattableString.Invariant($"Recorrido total: {kilometers:F2} km"));
    }

    // Private Methods
    private static string DescribeTasks(IReadOnlyList<Stop> route, int first, int end)
    {
        var descriptions = new List<string>();
        while (first < end)
        {
            var kind = route[first].Kind;
            var ids = new List<int>();
            do
            {
                ids.Add(route[first].PackageId);
                first++;
            }
            while (first < end && route[first].Kind == kind);

            var verb = kind == StopKind.Delivery ? "entregar" : "recoger";
            var noun = ids.Count == 1 ? "paquete" : "paquetes";
            var packages = ids.Count == 1
                ? ids[0].ToString()
                : $"{string.Join(", ", ids.Take(ids.Count - 1))} y {ids[^1]}";
            descriptions.Add($"{verb} {noun} {packages}");
        }

        return string.Join(" y ", descriptions);
    }
}
