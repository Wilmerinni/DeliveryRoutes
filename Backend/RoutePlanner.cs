using System.Collections.ObjectModel;

namespace Backend;

public sealed class RoutePlanner
{
    // Fields
    private int _restartCount;
    private string _start = string.Empty;
    private IReadOnlyList<Package> _packages = null!;
    private IReadOnlyDictionary<int, Package> _packagesById = null!;
    private ILookup<string, Package> _pickupsByLocation = null!;
    private ILookup<string, Package> _deliveriesByLocation = null!;
    private IReadOnlyDictionary<string, ShortestPaths<string>> _paths = null!;

    // Constructors
    public RoutePlanner(Graph<string> city, IReadOnlyList<Package> packages, string start)
    {
        if (!city.Contains(start))
        {
            throw new FormatException($"La posición inicial «{start}» no existe en el mapa.");
        }

        RestartCount = 256;
        Start = start;
        Packages = Array.AsReadOnly(packages.OrderBy(package => package.Id).ToArray());
        PackagesById = new ReadOnlyDictionary<int, Package>(Packages.ToDictionary(package => package.Id));
        PickupsByLocation = Packages.ToLookup(package => package.Pickup, StringComparer.Ordinal);
        DeliveriesByLocation = Packages.ToLookup(package => package.Delivery, StringComparer.Ordinal);

        var taskLocations = Packages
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

        var paths = new Dictionary<string, ShortestPaths<string>>(StringComparer.Ordinal);
        foreach (var source in taskLocations.Prepend(Start).Distinct(StringComparer.Ordinal))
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
        Paths = new ReadOnlyDictionary<string, ShortestPaths<string>>(paths);
    }

    // Properties
    public int RestartCount
    {
        get => _restartCount;
        private set => _restartCount = value;
    }

    public string Start
    {
        get => _start;
        private set => _start = value;
    }

    public IReadOnlyList<Package> Packages
    {
        get => _packages;
        private set => _packages = value;
    }

    public IReadOnlyDictionary<int, Package> PackagesById
    {
        get => _packagesById;
        private set => _packagesById = value;
    }

    public ILookup<string, Package> PickupsByLocation
    {
        get => _pickupsByLocation;
        private set => _pickupsByLocation = value;
    }

    public ILookup<string, Package> DeliveriesByLocation
    {
        get => _deliveriesByLocation;
        private set => _deliveriesByLocation = value;
    }

    public IReadOnlyDictionary<string, ShortestPaths<string>> Paths
    {
        get => _paths;
        private set => _paths = value;
    }

    // Public Methods
    public IReadOnlyList<Stop> Plan(int seed = 42)
    {
        var best = CompleteTasksAtVisits(ImproveByRelocation(NearestNeighbor(), Packages));
        var bestMeters = TotalDistance(best);
        var order = Packages.ToArray();
        var random = new Random(seed);
        var restarts = Packages.Count < 2 ? 0 : RestartCount;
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
        if (route.Count != Packages.Count * 2)
        {
            return false;
        }

        var pickedUp = new HashSet<int>();
        var delivered = new HashSet<int>();
        foreach (var stop in route)
        {
            if (!PackagesById.TryGetValue(stop.PackageId, out var package))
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

        return delivered.Count == Packages.Count;
    }

    public decimal TotalDistance(IReadOnlyList<Stop> route)
    {
        var meters = 0m;
        var current = Start;
        foreach (var stop in route)
        {
            meters += DistanceBetween(current, stop.Location);
            current = stop.Location;
        }

        return meters;
    }

    public decimal DistanceBetween(string from, string to) => Paths[from].DistanceTo(to);

    public IReadOnlyList<string> PathBetween(string from, string to) => Paths[from].PathTo(to);

    // Private Methods
    private List<Stop> CompleteTasksAtVisits(IReadOnlyList<Stop> route)
    {
        var completed = new List<Stop>(route.Count);
        var pickedUp = new HashSet<int>();
        var delivered = new HashSet<int>();
        string? previous = null;

        foreach (var location in route.Select(stop => stop.Location).Prepend(Start))
        {
            if (location == previous)
            {
                continue;
            }

            // Serving available tasks earlier can remove later visits to the same location.
            DeliverAt(location);
            foreach (var package in PickupsByLocation[location])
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
            foreach (var package in DeliveriesByLocation[location])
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
            var from = i == 0 ? Start : route[i - 1].Location;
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
        var available = Packages.Select(package => new Stop(package.Pickup, StopKind.Pickup, package.Id)).ToList();
        var route = new List<Stop>(Packages.Count * 2);
        var current = Start;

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
                var package = PackagesById[next.PackageId];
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
