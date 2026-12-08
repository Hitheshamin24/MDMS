using System.ComponentModel.DataAnnotations;

namespace MDMS.Application.DTOs.Bills;

public class GenerateBillRequest
{
    [Range(2000, 2100, ErrorMessage = "Year must be between 2000 and 2100.")]
    public int Year { get; set; } = DateTime.UtcNow.Year;

    [Range(1, 12, ErrorMessage = "Month must be between 1 and 12.")]
    public int Month { get; set; } = DateTime.UtcNow.Month;

    public Guid? ZoneId { get; set; }

    public Guid? MeterId { get; set; }
}
