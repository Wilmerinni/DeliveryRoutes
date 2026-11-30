using System.Globalization;

namespace Backend;

public static class PackageFile
{
    // Public members
    public static List<Package> Load(string path, Graph<string> city)
    {
        var tasks = new Dictionary<int, (int FirstLine, string? Pickup, string? Delivery)>();
        foreach (var (line, fields) in FlatFile.ReadRows(path, 3))
        {
            var location = fields[0];
            if (!city.Contains(location))
            {
                throw FlatFile.Error(path, line, $"La ubicación «{location}» no existe en el mapa.");
            }

            var isPickup = fields[1].Equals("Pickup", StringComparison.OrdinalIgnoreCase);
            if (!isPickup && !fields[1].Equals("Delivery", StringComparison.OrdinalIgnoreCase))
            {
                throw FlatFile.Error(path, line, $"La acción «{fields[1]}» debe ser Pickup o Delivery.");
            }

            if (!int.TryParse(fields[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out var id) || id <= 0)
            {
                throw FlatFile.Error(path, line, $"El número de paquete «{fields[2]}» debe ser un entero mayor que 0.");
            }

            if (!tasks.TryGetValue(id, out var pair))
            {
                pair.FirstLine = line;
            }

            if (isPickup)
            {
                if (pair.Pickup is not null)
                {
                    throw FlatFile.Error(path, line, $"El paquete {id} tiene más de una tarea Pickup.");
                }
                pair.Pickup = location;
            }
            else
            {
                if (pair.Delivery is not null)
                {
                    throw FlatFile.Error(path, line, $"El paquete {id} tiene más de una tarea Delivery.");
                }
                pair.Delivery = location;
            }

            tasks[id] = pair;
        }

        var packages = new List<Package>(tasks.Count);
        foreach (var (id, pair) in tasks.OrderBy(entry => entry.Key))
        {
            if (pair.Pickup is null || pair.Delivery is null)
            {
                var missing = pair.Pickup is null ? "Pickup" : "Delivery";
                throw FlatFile.Error(path, pair.FirstLine, $"Al paquete {id} le falta la tarea {missing}.");
            }

            packages.Add(new Package(id, pair.Pickup, pair.Delivery));
        }

        return packages;
    }
}
