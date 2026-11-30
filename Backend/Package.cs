namespace Backend;

public record struct Package
{
    // Fields
    private int _id;
    private string _pickup = string.Empty;
    private string _delivery = string.Empty;

    // Constructors
    public Package(int Id, string Pickup, string Delivery)
    {
        this.Id = Id;
        this.Pickup = Pickup;
        this.Delivery = Delivery;
    }

    // Properties
    public int Id
    {
        readonly get => _id;
        set => _id = value;
    }

    public string Pickup
    {
        readonly get => _pickup;
        set => _pickup = value;
    }

    public string Delivery
    {
        readonly get => _delivery;
        set => _delivery = value;
    }

    // Public Methods
    public readonly void Deconstruct(out int Id, out string Pickup, out string Delivery)
    {
        Id = this.Id;
        Pickup = this.Pickup;
        Delivery = this.Delivery;
    }
}
