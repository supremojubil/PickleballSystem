using PickleballSystem.Domain.Common;

namespace PickleballSystem.Domain.Entities;

/// <summary>
/// A pickleball business (the tenant). Logo, tax information, business hours and
/// receipt settings are added in the Organization Management step.
/// </summary>
public class Organization : BaseEntity
{
    public string Name { get; set; } = string.Empty;

    public string Slug { get; set; } = string.Empty;

    public string? ContactEmail { get; set; }

    public string? ContactPhone { get; set; }

    public string? Address { get; set; }

    public string CurrencyCode { get; set; } = "PHP";

    public string TimeZoneId { get; set; } = "Asia/Manila";

    public bool IsActive { get; set; } = true;

    public ICollection<Branch> Branches { get; set; } = new List<Branch>();
}
