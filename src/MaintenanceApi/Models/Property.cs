namespace MaintenanceApi.Models;

public class Property
{
    public int Id { get; set; }
    public string Name { get; set; } = null!;
    public string Address { get; set; } = null!;
    public string City { get; set; } = null!;

    public ICollection<Unit> Units { get; set; } = new List<Unit>();
}
