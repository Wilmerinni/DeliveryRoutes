namespace Backend;

public sealed class Graph<T> where T : notnull
{
    // Fields
    private Dictionary<T, List<Edge<T>>> _adjacency = null!;

    // Constructors
    public Graph()
    {
        Adjacency = new Dictionary<T, List<Edge<T>>>();
    }

    // Properties
    public Dictionary<T, List<Edge<T>>> Adjacency
    {
        // Return a snapshot of the vertices and their outgoing edges.
        get => _adjacency.ToDictionary(pair => pair.Key, pair => pair.Value.ToList(), _adjacency.Comparer);
        private set => _adjacency = value;
    }

    public IReadOnlyCollection<T> Locations => _adjacency.Keys;

    // Public Methods
    public bool Contains(T location) => _adjacency.ContainsKey(location);

    public IReadOnlyList<Edge<T>> EdgesFrom(T location) => _adjacency[location];

    public void AddEdge(T from, T to, decimal meters)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(meters);

        if (!_adjacency.TryGetValue(from, out var outgoing))
        {
            outgoing = new List<Edge<T>>();
            _adjacency.Add(from, outgoing);
        }

        _adjacency.TryAdd(to, new List<Edge<T>>());
        outgoing.Add(new Edge<T>(to, meters));
    }
}
