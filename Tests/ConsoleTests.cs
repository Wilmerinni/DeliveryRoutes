using System.Diagnostics;
using System.Globalization;

namespace Tests;

internal static class ConsoleTests
{
    // Public Methods
    public static void MiniArguments()
    {
        var lines = SuccessfulOutput(Run(null, MiniCity(), MiniPackages(), "A"));
        TestAssert.Equal("Posición inicial: A", lines[0]);
        TestAssert.Equal("Paquetes: 3 Ubicaciones: 7 Calles: 7 (1 de un solo sentido)", lines[1]);
        TestAssert.Equal("1. Ir de A a E (550 m): recoger paquete 2.", lines[2]);
        TestAssert.Equal("4. Ir de D a G (520 m): entregar paquete 1 y recoger paquete 3.", lines[8]);
        TestAssert.Equal("   Camino: C -> D", lines[7]);
        TestAssert.Equal(5, lines.Count(line => char.IsAsciiDigit(line[0])));
        TestAssert.Equal("Todos los paquetes fueron recogidos y entregados.", lines[^2]);
        TestAssert.Equal("Recorrido total: 2.44 km", lines[^1]);
    }

    public static void WorkshopArguments()
    {
        var lines = SuccessfulOutput(Run(null, TestData.PathFor("city.txt"), TestData.PathFor("packages.txt"), "D"));
        TestAssert.Equal("Posición inicial: D", lines[0]);
        TestAssert.Equal("Paquetes: 30 Ubicaciones: 100 Calles: 142 (30 de un solo sentido)", lines[1]);
        TestAssert.Equal("1. En D: recoger paquete 18.", lines[2]);
        TestAssert.True(lines[3].StartsWith("2. Ir de D a ", StringComparison.Ordinal),
            "The first pickup must have no path line.");
        TestAssert.Equal("Todos los paquetes fueron recogidos y entregados.", lines[^2]);
        const string prefix = "Recorrido total: ";
        TestAssert.True(lines[^1].StartsWith(prefix, StringComparison.Ordinal)
            && lines[^1].EndsWith(" km", StringComparison.Ordinal), "Expected the total in kilometers.");
        var kilometers = decimal.Parse(lines[^1][prefix.Length..^3], CultureInfo.InvariantCulture);
        TestAssert.True(kilometers <= 30.38m, "The console must show the optimized route.");
    }

    public static void InteractiveInput()
    {
        var input = $"{MiniCity()}\n{MiniPackages()}\n A \n";
        var lines = SuccessfulOutput(Run(input));
        TestAssert.SequenceEqual(
            new[] { "Ruta del archivo de la ciudad:", "Ruta del archivo de paquetes:", "Posición inicial:" },
            lines.Take(3));
        TestAssert.Equal("Posición inicial: A", lines[3]);
        TestAssert.Equal("Recorrido total: 2.44 km", lines[^1]);
        CheckError(Run(string.Empty), 2, "Se necesitan las rutas");
    }

    public static void InvalidInput()
    {
        CheckError(Run(null, MiniCity()), 2, "Uso:");
        CheckError(Run(null, MiniCity(), MiniPackages(), "a"), 1, "posición inicial «a»");
        CheckError(Run(null, TestData.PathFor("missing_city.txt"), MiniPackages(), "A"), 1, "missing_city.txt");

        TestData.WithFile("# comment\nA,B,0,OneWay", path =>
            CheckError(Run(null, path, MiniPackages(), "A"), 1, "línea 2", "número positivo"));
        TestData.WithFile("A,Pickup,1\nB,Pickup,1", path =>
            CheckError(Run(null, MiniCity(), path, "A"), 1, "línea 2", "más de una tarea Pickup"));
        TestData.WithFile("A,B,10,OneWay", city =>
            TestData.WithFile("A,Pickup,1\nB,Delivery,1", packages =>
                CheckError(Run(null, city, packages, "A"), 1, "No se puede llegar de «B» a «A»")));
    }

    public static void DecimalMeters()
    {
        TestData.WithFile("A,B,1220.5,TwoWay", city =>
            TestData.WithFile("A,Pickup,1\nB,Delivery,1\nB,Pickup,2\nB,Delivery,2", packages =>
            {
                var lines = SuccessfulOutput(Run(null, city, packages, "A"));
                TestAssert.Equal("1. En A: recoger paquete 1.", lines[2]);
                TestAssert.Equal(
                    "2. Ir de A a B (1220.5 m): entregar paquete 1 y recoger paquete 2 y entregar paquete 2.",
                    lines[3]);
                TestAssert.Equal("Recorrido total: 1.22 km", lines[^1]);
            }));
    }

    // Private Methods
    private static string MiniCity() => TestData.PathFor("city_mini.txt");

    private static string MiniPackages() => TestData.PathFor("packages_mini.txt");

    private static string[] SuccessfulOutput((int ExitCode, string Output, string Error) result)
    {
        TestAssert.True(result.ExitCode == 0, $"Expected exit 0. Got {result.ExitCode}. {result.Error}");
        TestAssert.Equal(string.Empty, result.Error);
        return result.Output.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
    }

    private static void CheckError((int ExitCode, string Output, string Error) result, int exitCode, params string[] parts)
    {
        TestAssert.Equal(exitCode, result.ExitCode);
        TestAssert.True(!result.Output.Contains("Recorrido total", StringComparison.Ordinal),
            "Invalid input must not produce a route.");
        foreach (var part in parts)
        {
            TestAssert.True(result.Error.Contains(part, StringComparison.Ordinal),
                $"Expected «{part}» in standard error. Got «{result.Error}».");
        }
    }

    private static (int ExitCode, string Output, string Error) Run(string? input, params string[] arguments)
    {
        var command = new ProcessStartInfo("dotnet")
        {
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
        };
        command.ArgumentList.Add(Path.Combine(AppContext.BaseDirectory, "Frontend.Console.dll"));
        foreach (var argument in arguments)
        {
            command.ArgumentList.Add(argument);
        }

        using var process = Process.Start(command) ?? throw new InvalidOperationException("Could not start the console.");
        var output = process.StandardOutput.ReadToEndAsync();
        var error = process.StandardError.ReadToEndAsync();
        process.StandardInput.Write(input);
        process.StandardInput.Close();
        if (!process.WaitForExit(20_000))
        {
            process.Kill(entireProcessTree: true);
            throw new TimeoutException("The console did not finish within 20 seconds.");
        }

        return (process.ExitCode, output.GetAwaiter().GetResult(), error.GetAwaiter().GetResult());
    }
}
