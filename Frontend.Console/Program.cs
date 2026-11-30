using Backend;
using Frontend;

if (args.Length != 3 || args.Any(string.IsNullOrWhiteSpace))
{
    Console.Error.WriteLine("Uso: dotnet run --project Frontend.Console -- <mapa> <paquetes> <posición>");
    return 2;
}

var start = args[2].Trim();
try
{
    var city = CityFile.Load(args[0]);
    var packages = PackageFile.Load(args[1], city.Graph);
    var planner = new RoutePlanner(city.Graph, packages, start);
    var route = planner.Plan();
    RoutePrinter.Print(Console.Out, city, packages.Count, start, planner, route);
    return 0;
}
catch (Exception error) when (
    error is FormatException or IOException or UnauthorizedAccessException or ArgumentException or OverflowException)
{
    Console.Error.WriteLine($"Error: {error.Message}");
    return 1;
}
