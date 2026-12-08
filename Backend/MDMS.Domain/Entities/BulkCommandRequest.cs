using MDMS.Domain.Common;
using MDMS.Domain.Enums;

namespace MDMS.Domain.Entities;

public class BulkCommandRequest : BaseEntity
{
    public MeterCommandType CommandType { get; set; }

    public Guid RequestedBy { get; set; }

    public User Requester { get; set; } = null!;

    public int TotalMeters { get; set; }

    public int SucceededCount { get; set; }

    public int FailedCount { get; set; }

    public ICollection<MeterCommand> Commands { get; set; }
        = new List<MeterCommand>();
}