namespace Backend;

public record struct Edge<T> where T : notnull
{
    // Fields
    private T _to = default!;
    private decimal _meters;

    // Constructors
    public Edge(T To, decimal Meters)
    {
        this.To = To;
        this.Meters = Meters;
    }

    // Properties
    public T To
    {
        readonly get => _to;
        set => _to = value;
    }

    public decimal Meters
    {
        readonly get => _meters;
        set => _meters = value;
    }

    // Public Methods
    public readonly void Deconstruct(out T To, out decimal Meters)
    {
        To = this.To;
        Meters = this.Meters;
    }
}
