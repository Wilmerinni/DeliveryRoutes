using System.Globalization;

namespace Backend;

public static class CityFile
{
    // Public members
    public static CityMap Load(string path)
    {
        var graph = new Graph<string>();
        var streets = new HashSet<(string, string)>();
        var oneWayCount = 0;

        foreach (var (line, fields) in FlatFile.ReadRows(path, 4))
        {
            var from = fields[0];
            var to = fields[1];
            if (!decimal.TryParse(fields[2], NumberStyles.Float, CultureInfo.InvariantCulture, out var meters)
                || meters <= 0)
            {
                throw FlatFile.Error(path, line, $"La distancia «{fields[2]}» debe ser un número positivo.");
            }

            var oneWay = fields[3].Equals("OneWay", StringComparison.OrdinalIgnoreCase);
            if (!oneWay && !fields[3].Equals("TwoWay", StringComparison.OrdinalIgnoreCase))
            {
                throw FlatFile.Error(path, line, $"El sentido «{fields[3]}» debe ser OneWay o TwoWay.");
            }

            var street = string.CompareOrdinal(from, to) <= 0 ? (from, to) : (to, from);
            if (!streets.Add(street))
            {
                throw FlatFile.Error(path, line, $"La calle entre «{from}» y «{to}» está repetida.");
            }

            graph.AddEdge(from, to, meters);
            if (oneWay)
            {
                oneWayCount++;
            }
            else
            {
                graph.AddEdge(to, from, meters);
            }
        }

        if (streets.Count == 0)
        {
            throw new FormatException($"El mapa «{path}» no contiene calles.");
        }

        return new CityMap(graph, streets.Count, oneWayCount);
    }
}
