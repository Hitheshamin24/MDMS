using MDMS.Application.Common;

namespace MDMS.Application.DTOs.Zones;

public class ZoneQueryRequest : BaseQueryRequest
{
    public bool? IsActive { get; set; }
}
