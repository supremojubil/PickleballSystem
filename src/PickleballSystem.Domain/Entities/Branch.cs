using PickleballSystem.Domain.Common;

namespace PickleballSystem.Domain.Entities;

public class Branch : TenantEntity
{
    public string Name { get; set; } = string.Empty;

    /// <summary>Short code, unique within the organization (for example MAIN).</summary>
    public string Code { get; set; } = string.Empty;

    public string? Address { get; set; }

    public string? ContactPhone { get; set; }

    public string TimeZoneId { get; set; } = "Asia/Manila";

    public bool IsActive { get; set; } = true;
}
