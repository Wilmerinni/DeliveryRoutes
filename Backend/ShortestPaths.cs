namespace Backend;

public sealed class ShortestPaths<T> where T : notnull
{
    // Fields
    private readonly Dictionary<T, decimal> distances;
    private readonly Dictionary<T, T> previous;

    // Public members
    public static ShortestPaths<T> From(Graph<T> graph, T source)
    {
        if (!graph.Contains(source))
        {
            throw new ArgumentException($"La ubicación «{source}» no existe en el mapa.", nameof(source));
        }

        var distances = new Dictionary<T, decimal> { [source] = 0 };
        var previous = new Dictionary<T, T>();
        var queue = new PriorityQueue<T, (decimal Meters, long Order)>();
        long order = 0;
        queue.Enqueue(source, (0, order++));

        while (queue.TryDequeue(out var location, out var priority))
        {
            // A shorter path may have been queued after this entry was added.
            if (priority.Meters != distances[location])
            {
                continue;
            }

            foreach (var edge in graph.EdgesFrom(location))
            {
                var candidate = priority.Meters + edge.Meters;
                if (distances.TryGetValue(edge.To, out var known) && known <= candidate)
                {
                    continue;
                }

                distances[edge.To] = candidate;
                previous[edge.To] = location;
                queue.Enqueue(edge.To, (candidate, order++));
            }
        }

        return new ShortestPaths<T>(distances, previous);
    }

    public bool TryGetDistance(T destination, out decimal meters) => distances.TryGetValue(destination, out meters);

    public decimal DistanceTo(T destination) => distances[destination];

    public IReadOnlyList<T> PathTo(T destination)
    {
        if (!distances.ContainsKey(destination))
        {
            return Array.Empty<T>();
        }

        var path = new List<T> { destination };
        var current = destination;
        while (previous.TryGetValue(current, out var predecessor))
        {
            path.Add(predecessor);
            current = predecessor;
        }

        path.Reverse();
        return path;
    }

    // Private members
    private ShortestPaths(Dictionary<T, decimal> distances, Dictionary<T, T> previous)
    {
        this.distances = distances;
        this.previous = previous;
    }
}
