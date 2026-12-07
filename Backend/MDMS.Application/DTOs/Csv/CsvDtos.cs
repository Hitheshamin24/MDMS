using System.ComponentModel.DataAnnotations;
using MDMS.Domain.Enums;

namespace MDMS.Application.DTOs.Csv;

public class CustomerCsvRowDto
{
    public string FullName { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public string Phone { get; set; } = string.Empty;

    public Guid? ZoneId { get; set; }

    public string ZoneName { get; set; } = string.Empty;
}

public class MeterCsvRowDto
{
    public string MeterNumber { get; set; } = string.Empty;

    public Guid? CustomerId { get; set; }

    public string CustomerEmail { get; set; } = string.Empty;

    public Guid? ZoneId { get; set; }

    public string ZoneName { get; set; } = string.Empty;

    public DateTime InstalledDate { get; set; }

    public string TariffCategory { get; set; } = string.Empty;

    public MeterStatus Status { get; set; } = MeterStatus.Active;
}

public class CsvRowValidationResult<T>
{
    public int RowNumber { get; set; }

    public bool IsValid => Errors.Count == 0;

    public List<string> Errors { get; set; } = new();

    public T? Data { get; set; }
}

public class CsvImportResult<T>
{
    public int TotalRows { get; set; }

    public int ValidCount { get; set; }

    public int InvalidCount { get; set; }

    public int ImportedCount { get; set; }

    public bool IsPreview { get; set; }

    public List<string> Headers { get; set; } = new();

    public List<CsvRowValidationResult<T>> Rows { get; set; } = new();
}

public class BulkDeactivateRequest
{
    [Required]
    [MinLength(1)]
    public List<Guid> Ids { get; set; } = new();
}

public class BulkDeactivateItemResult
{
    public string Identifier { get; set; } = string.Empty;

    public bool Succeeded { get; set; }

    public string? Error { get; set; }
}

public class BulkDeactivateResult
{
    public int RequestedCount { get; set; }

    public int DeactivatedCount { get; set; }

    public int FailedCount { get; set; }

    public List<BulkDeactivateItemResult> Results { get; set; } = new();
}
