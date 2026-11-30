namespace Backend;

public enum StopKind { Pickup, Delivery }

public record struct Stop
{
    // Fields
    private string _location = string.Empty;
    private StopKind _kind;
    private int _packageId;

    // Constructors
    public Stop(string Location, StopKind Kind, int PackageId)
    {
        this.Location = Location;
        this.Kind = Kind;
        this.PackageId = PackageId;
    }

    // Properties
    public string Location
    {
        readonly get => _location;
        set => _location = value;
    }

    public StopKind Kind
    {
        readonly get => _kind;
        set => _kind = value;
    }

    public int PackageId
    {
        readonly get => _packageId;
        set => _packageId = value;
    }

    // Public Methods
    public readonly void Deconstruct(out string Location, out StopKind Kind, out int PackageId)
    {
        Location = this.Location;
        Kind = this.Kind;
        PackageId = this.PackageId;
    }
}
