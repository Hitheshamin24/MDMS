using System.ComponentModel.DataAnnotations;

namespace MDMS.Application.DTOs.Zones;

public class UpdateZoneRequest
{
    [Required]
    [StringLength(100, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [StringLength(150, MinimumLength = 2)]
    public string Location { get; set; } = string.Empty;

    [Required]
    [StringLength(10, MinimumLength = 4)]
    public string Pincode { get; set; } = string.Empty;

    [StringLength(500)]
    public string? Description { get; set; }

    public Guid? AssignedAdminId { get; set; }
}
