namespace MDMS.Web.Models.DTOs;

public class UserDto
{
    public Guid Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public int Role { get; set; }
    public Guid ZoneId { get; set; }
    public string ZoneName { get; set; } = string.Empty;
    public int Status { get; set; }
}