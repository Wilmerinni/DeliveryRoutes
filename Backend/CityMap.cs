namespace Backend;

public sealed record CityMap
{
    // Fields
    private Graph<string> _graph = null!;
    private int _streetCount;
    private int _oneWayStreetCount;

    // Constructors
    public CityMap(Graph<string> Graph, int StreetCount, int OneWayStreetCount)
    {
        this.Graph = Graph;
        this.StreetCount = StreetCount;
        this.OneWayStreetCount = OneWayStreetCount;
    }

    // Properties
    public Graph<string> Graph
    {
        get => _graph;
        set => _graph = value;
    }

    public int StreetCount
    {
        get => _streetCount;
        set => _streetCount = value;
    }

    public int OneWayStreetCount
    {
        get => _oneWayStreetCount;
        set => _oneWayStreetCount = value;
    }

    // Public Methods
    public void Deconstruct(out Graph<string> Graph, out int StreetCount, out int OneWayStreetCount)
    {
        Graph = this.Graph;
        StreetCount = this.StreetCount;
        OneWayStreetCount = this.OneWayStreetCount;
    }
}
