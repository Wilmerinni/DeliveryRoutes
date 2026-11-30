using Backend;

namespace Tests;

internal static class CityFileTests
{
    // Public Methods
    public static void WorkshopCity()
    {
        var city = CityFile.Load(TestData.PathFor("city.txt"));
        TestAssert.Equal(100, city.Graph.Locations.Count);
        TestAssert.Equal(142, city.StreetCount);
        TestAssert.Equal(30, city.OneWayStreetCount);
        TestAssert.Equal(254, city.Graph.Locations.Sum(location => city.Graph.EdgesFrom(location).Count));
        TestAssert.True(city.Graph.EdgesFrom("BC").Contains(new Edge<string>("A", 260)), "BC -> A is missing.");
        TestAssert.True(city.Graph.EdgesFrom("A").All(edge => edge.To != "BC"), "A -> BC is forbidden.");
    }

    public static void MiniCity()
    {
        var city = CityFile.Load(TestData.PathFor("city_mini.txt"));
        TestAssert.Equal(7, city.Graph.Locations.Count);
        TestAssert.Equal(7, city.StreetCount);
        TestAssert.Equal(1, city.OneWayStreetCount);
        TestAssert.True(city.Graph.EdgesFrom("D").All(edge => edge.To != "C"), "D -> C is forbidden.");
        TestAssert.True(city.Graph.EdgesFrom("G").Contains(new Edge<string>("F", 120)), "G -> F is missing.");
    }

    public static void AcceptedFields()
    {
        TestData.WithFile("\n  # comment\n A , B , 12.5 , tWoWaY \nB,C,2,ONEWAY", path =>
        {
            var city = CityFile.Load(path);
            TestAssert.Equal(2, city.StreetCount);
            TestAssert.Equal(1, city.OneWayStreetCount);
            TestAssert.Equal(new Edge<string>("B", 12.5m), city.Graph.EdgesFrom("A").Single());
            TestAssert.True(city.Graph.EdgesFrom("B").Contains(new Edge<string>("A", 12.5m)), "B -> A is missing.");
            TestAssert.Equal(0, city.Graph.EdgesFrom("C").Count);
            TestAssert.True(!city.Graph.Contains("a"), "Location names must be case-sensitive.");
        });
    }

    public static void InvalidRows()
    {
        var rows = new (string Row, string Error)[]
        {
            ("A,B,100", "4 campos"),
            ("A,B,100,OneWay,extra", "4 campos"),
            ("A,,100,OneWay", "4 campos"),
            ("A,B,wrong,OneWay", "número positivo"),
            ("A,B,NaN,OneWay", "número positivo"),
            ("A,B,0,OneWay", "número positivo"),
            ("A,B,-100,OneWay", "número positivo"),
            ("A,B,100,Sideways", "OneWay o TwoWay"),
        };

        foreach (var (row, error) in rows)
        {
            TestData.WithFile($"# comment\n\n{row}\n", path =>
                TestAssert.Throws<FormatException>(() => CityFile.Load(path), path, "línea 3", error));
        }

        foreach (var row in new[] { "A,B,20,OneWay", "B,A,20,OneWay" })
        {
            TestData.WithFile($"A,B,10,TwoWay\n{row}\n", path =>
                TestAssert.Throws<FormatException>(() => CityFile.Load(path), path, "línea 2", "repetida"));
        }
    }

    public static void EmptyCity()
    {
        TestData.WithFile("# no streets\n\n", path =>
            TestAssert.Throws<FormatException>(() => CityFile.Load(path), path, "no contiene calles"));
    }
}
