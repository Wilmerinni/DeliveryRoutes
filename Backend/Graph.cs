namespace Backend;

public sealed class Graph<T> where T : notnull
{
    // Fields
    private readonly Dictionary<T, List<Edge<T>>> adjacency = new();

    // Public members
    public IReadOnlyCollection<T> Locations => adjacency.Keys;

    public bool Contains(T location) => adjacency.ContainsKey(location);

    public IReadOnlyList<Edge<T>> EdgesFrom(T location) => adjacency[location];

    public void AddEdge(T from, T to, decimal meters)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(meters);

        if (!adjacency.TryGetValue(from, out var outgoing))
        {
            outgoing = new List<Edge<T>>();
            adjacency.Add(from, outgoing);
        }

        adjacency.TryAdd(to, new List<Edge<T>>());
        outgoing.Add(new Edge<T>(to, meters));
    }
}
