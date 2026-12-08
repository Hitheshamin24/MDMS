using MDMS.Domain.Common;

namespace MDMS.Domain.Entities;

public class Zone : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public string Location { get; set; } = string.Empty;
    public string Pincode { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public Guid? AssignedAdminId { get; set; }
    public bool IsActive { get; set; } = true;
    public User? AssignedAdmin { get; set; }

    public ZoneSettings? Settings { get; set; }
    public ICollection<User> Users { get; set; } = new List<User>();
    public ICollection<Meter> Meters { get; set; } = new List<Meter>();
    public ICollection<Alert> Alerts { get; set; } = new List<Alert>();

}