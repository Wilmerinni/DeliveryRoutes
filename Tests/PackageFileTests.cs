using Backend;

namespace Tests;

internal static class PackageFileTests
{
    // Public members
    public static void WorkshopPackages()
    {
        var city = CityFile.Load(TestData.PathFor("city.txt")).Graph;
        var packages = PackageFile.Load(TestData.PathFor("packages.txt"), city);
        TestAssert.Equal(30, packages.Count);
        TestAssert.Equal(new Package(1, "CN", "M"), packages[0]);
        TestAssert.Equal(new Package(18, "D", "BF"), packages[17]);
        TestAssert.Equal(new Package(30, "AM", "BW"), packages[^1]);

        var mini = PackageFile.Load(TestData.PathFor("packages_mini.txt"), LoadMiniCity());
        TestAssert.Equal(3, mini.Count);
        TestAssert.Equal(new Package(1, "C", "G"), mini[0]);
        TestAssert.Equal(new Package(2, "E", "D"), mini[1]);
        TestAssert.Equal(new Package(3, "G", "A"), mini[2]);
    }

    public static void UnorderedTasks()
    {
        var city = LoadMiniCity();
        TestData.WithFile("  # comment\n A , delivery , 42\n\nG,pIcKuP,2\n E , PICKUP , 42\nG,DELIVERY,2", path =>
        {
            var packages = PackageFile.Load(path, city);
            TestAssert.Equal(2, packages.Count);
            TestAssert.Equal(new Package(2, "G", "G"), packages[0]);
            TestAssert.Equal(new Package(42, "E", "A"), packages[1]);
        });
    }

    public static void InvalidRows()
    {
        var city = LoadMiniCity();
        var rows = new (string Row, string Error)[]
        {
            ("A,Pickup", "3 campos"),
            ("A,Pickup,1,extra", "3 campos"),
            ("A,,1", "3 campos"),
            ("a,Pickup,1", "no existe en el mapa"),
            ("Z,Delivery,1", "no existe en el mapa"),
            ("A,Drop,1", "Pickup o Delivery"),
            ("A,Pickup,0", "entero mayor que 0"),
            ("A,Pickup,-1", "entero mayor que 0"),
            ("A,Pickup,1.5", "entero mayor que 0"),
            ("A,Pickup,number", "entero mayor que 0"),
            ("A,Pickup,2147483648", "entero mayor que 0"),
        };

        foreach (var (row, error) in rows)
        {
            TestData.WithFile($"# comment\n\n{row}\n", path =>
                TestAssert.Throws<FormatException>(() => PackageFile.Load(path, city), path, "línea 3", error));
        }
    }

    public static void InvalidPairs()
    {
        var city = LoadMiniCity();
        foreach (var action in new[] { "Pickup", "Delivery" })
        {
            TestData.WithFile($"A,{action},9\n\nB,{action},9", path =>
                TestAssert.Throws<FormatException>(
                    () => PackageFile.Load(path, city), path, "línea 3", $"más de una tarea {action}"));

            var missing = action == "Pickup" ? "Delivery" : "Pickup";
            TestData.WithFile($"# comment\nG,{action},9", path =>
                TestAssert.Throws<FormatException>(
                    () => PackageFile.Load(path, city), path, "línea 2", $"le falta la tarea {missing}"));
        }
    }

    // Private members
    private static Graph<string> LoadMiniCity() => CityFile.Load(TestData.PathFor("city_mini.txt")).Graph;
}
