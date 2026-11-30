namespace Backend;

public sealed class RoutePlanner
{
    // Fields
    private const int RestartCount = 256;

    private readonly string start;
    private readonly Package[] packages;
    private readonly Dictionary<int, Package> packagesById;
    private readonly ILookup<string, Package> pickupsByLocation;
    private readonly ILookup<string, Package> deliveriesByLocation;
    private readonly Dictionary<string, ShortestPaths<string>> paths = new(StringComparer.Ordinal);

    // Public members
    public RoutePlanner(Graph<string> city, IReadOnlyList<Package> packages, string start)
    {
        if (!city.Contains(start))
        {
            throw new FormatException($"La posición inicial «{start}» no existe en el mapa.");
        }

        this.start = start;
        this.packages = packages.OrderBy(package => package.Id).ToArray();
        packagesById = this.packages.ToDictionary(package => package.Id);
        pickupsByLocation = this.packages.ToLookup(package => package.Pickup, StringComparer.Ordinal);
        deliveriesByLocation = this.packages.ToLookup(package => package.Delivery, StringComparer.Ordinal);

        var taskLocations = this.packages
            .SelectMany(package => new[] { package.Pickup, package.Delivery })
            .Distinct(StringComparer.Ordinal)
            .ToArray();
        foreach (var location in taskLocations)
        {
            if (!city.Contains(location))
            {
                throw new FormatException($"La ubicación «{location}» no existe en el mapa.");
            }
        }

        foreach (var source in taskLocations.Prepend(start).Distinct(StringComparer.Ordinal))
        {
            var from = ShortestPaths<string>.From(city, source);
            foreach (var destination in taskLocations)
            {
                if (!from.TryGetDistance(destination, out _))
                {
                    throw new FormatException($"No se puede llegar de «{source}» a «{destination}» siguiendo las calles.");
                }
            }
            paths.Add(source, from);
        }
    }

    public IReadOnlyList<Stop> Plan(int seed = 42)
    {
        var best = CompleteTasksAtVisits(ImproveByRelocation(NearestNeighbor(), packages));
        var bestMeters = TotalDistance(best);
        var order = (Package[])packages.Clone();
        var random = new Random(seed);
        var restarts = packages.Length < 2 ? 0 : RestartCount;
        for (var attempt = 0; attempt <= restarts; attempt++)
        {
            if (attempt > 0)
            {
                random.Shuffle(order);
            }

            var relocated = ImproveByRelocation(BuildByInsertion(order), order);
            var candidate = CompleteTasksAtVisits(relocated);
            var meters = TotalDistance(candidate);
            if (meters < bestMeters)
            {
                best = candidate;
                bestMeters = meters;
            }
        }

        EnsureValid(best);
        return best;
    }

    public bool IsValid(IReadOnlyList<Stop> route)
    {
        if (route.Count != packages.Length * 2)
        {
            return false;
        }

        var pickedUp = new HashSet<int>();
        var delivered = new HashSet<int>();
        foreach (var stop in route)
        {
            if (!packagesById.TryGetValue(stop.PackageId, out var package))
            {
                return false;
            }

            if (stop.Kind == StopKind.Pickup && stop.Location == package.Pickup && pickedUp.Add(stop.PackageId))
            {
                continue;
            }

            if (stop.Kind == StopKind.Delivery && stop.Location == package.Delivery
                && pickedUp.Contains(stop.PackageId) && delivered.Add(stop.PackageId))
            {
                continue;
            }

            return false;
        }

        return delivered.Count == packages.Length;
    }

    public decimal TotalDistance(IReadOnlyList<Stop> route)
    {
        var meters = 0m;
        var current = start;
        foreach (var stop in route)
        {
            meters += DistanceBetween(current, stop.Location);
            current = stop.Location;
        }

        return meters;
    }

    public decimal DistanceBetween(string from, string to) => paths[from].DistanceTo(to);

    public IReadOnlyList<string> PathBetween(string from, string to) => paths[from].PathTo(to);

    // Private members
    private List<Stop> CompleteTasksAtVisits(IReadOnlyList<Stop> route)
    {
        var completed = new List<Stop>(route.Count);
        var pickedUp = new HashSet<int>();
        var delivered = new HashSet<int>();
        string? previous = null;

        foreach (var location in route.Select(stop => stop.Location).Prepend(start))
        {
            if (location == previous)
            {
                continue;
            }

            // Serving available tasks earlier can remove later visits to the same location.
            DeliverAt(location);
            foreach (var package in pickupsByLocation[location])
            {
                if (pickedUp.Add(package.Id))
                {
                    completed.Add(new Stop(location, StopKind.Pickup, package.Id));
                }
            }
            DeliverAt(location); // A package can have both tasks at this location.
            previous = location;
        }

        return completed;

        void DeliverAt(string location)
        {
            foreach (var package in deliveriesByLocation[location])
            {
                if (pickedUp.Contains(package.Id) && delivered.Add(package.Id))
                {
                    completed.Add(new Stop(location, StopKind.Delivery, package.Id));
                }
            }
        }
    }

    private void EnsureValid(IReadOnlyList<Stop> route)
    {
        if (!IsValid(route))
        {
            throw new InvalidOperationException("La ruta calculada tiene tareas incorrectas o fuera de orden.");
        }
    }

    private List<Stop> ImproveByRelocation(List<Stop> route, IReadOnlyList<Package> order)
    {
        var routeMeters = TotalDistance(route);
        decimal passStartMeters;
        do
        {
            passStartMeters = routeMeters;
            foreach (var package in order)
            {
                var candidate = new List<Stop>(route);
                candidate.RemoveAll(stop => stop.PackageId == package.Id);
                InsertPackage(candidate, package);
                var candidateMeters = TotalDistance(candidate);
                if (candidateMeters >= routeMeters)
                {
                    continue;
                }

                EnsureValid(candidate);
                route = candidate;
                routeMeters = candidateMeters;
            }
        }
        while (routeMeters < passStartMeters);

        return route;
    }

    private List<Stop> BuildByInsertion(IReadOnlyList<Package> order)
    {
        var route = new List<Stop>(order.Count * 2);
        foreach (var package in order)
        {
            InsertPackage(route, package);
        }

        return route;
    }

    private void InsertPackage(List<Stop> route, Package package)
    {
        var gaps = new (decimal Pickup, decimal Delivery, decimal Both)[route.Count + 1];
        for (var i = 0; i < gaps.Length; i++)
        {
            var from = i == 0 ? start : route[i - 1].Location;
            var to = i == route.Count ? null : route[i].Location;
            var pickup = AddedDistance(from, package.Pickup, to);
            var delivery = AddedDistance(from, package.Delivery, to);
            var both = pickup + AddedDistance(package.Pickup, package.Delivery, to);
            gaps[i] = (pickup, delivery, both);
        }

        var best = (Meters: decimal.MaxValue, Pickup: 0, Delivery: 0);
        for (var pickup = 0; pickup < gaps.Length; pickup++)
        {
            for (var delivery = pickup; delivery < gaps.Length; delivery++)
            {
                // Separate gaps replace different legs, so their added distances can be summed.
                var meters = pickup == delivery
                    ? gaps[pickup].Both
                    : gaps[pickup].Pickup + gaps[delivery].Delivery;
                if (meters < best.Meters)
                {
                    best = (meters, pickup, delivery);
                }
            }
        }

        route.Insert(best.Pickup, new Stop(package.Pickup, StopKind.Pickup, package.Id));
        route.Insert(best.Delivery + 1, new Stop(package.Delivery, StopKind.Delivery, package.Id));
    }

    private decimal AddedDistance(string from, string inserted, string? to)
    {
        var added = DistanceBetween(from, inserted);
        if (to is not null)
        {
            added += DistanceBetween(inserted, to) - DistanceBetween(from, to);
        }

        return added;
    }

    private List<Stop> NearestNeighbor()
    {
        var available = packages.Select(package => new Stop(package.Pickup, StopKind.Pickup, package.Id)).ToList();
        var route = new List<Stop>(packages.Length * 2);
        var current = start;

        while (available.Count > 0)
        {
            var nextIndex = 0;
            var nearestMeters = DistanceBetween(current, available[0].Location);
            for (var i = 1; i < available.Count; i++)
            {
                var meters = DistanceBetween(current, available[i].Location);
                if (meters < nearestMeters)
                {
                    nextIndex = i;
                    nearestMeters = meters;
                }
            }

            var next = available[nextIndex];
            route.Add(next);
            current = next.Location;
            if (next.Kind == StopKind.Pickup)
            {
                var package = packagesById[next.PackageId];
                available[nextIndex] = new Stop(package.Delivery, StopKind.Delivery, package.Id);
            }
            else
            {
                available.RemoveAt(nextIndex);
            }
        }

        return route;
    }
}
