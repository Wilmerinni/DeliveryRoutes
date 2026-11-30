using Backend;

namespace Frontend;

internal static class Program
{
    // Public Methods
    public static int Main(string[] args)
    {
        if (args.Length == 0)
        {
            args =
            [
                ReadInput("Ruta del archivo de la ciudad:"),
                ReadInput("Ruta del archivo de paquetes:"),
                ReadInput("Posición inicial:"),
            ];
        }

        if (args.Length != 3)
        {
            Console.Error.WriteLine("Uso: dotnet run --project Frontend.Console -- <mapa> <paquetes> <posición>");
            return 2;
        }

        if (args.Any(string.IsNullOrWhiteSpace))
        {
            Console.Error.WriteLine("Error: Se necesitan las rutas de ambos archivos y la posición inicial.");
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
    }

    // Private Methods
    private static string ReadInput(string prompt)
    {
        Console.WriteLine(prompt);
        return Console.ReadLine()?.Trim() ?? string.Empty;
    }
}
