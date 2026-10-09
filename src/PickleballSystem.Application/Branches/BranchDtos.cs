using System.ComponentModel.DataAnnotations;

namespace PickleballSystem.Application.Branches;

public class BranchDto {
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Code { get; set; } = string.Empty;

    public string? Address { get; set; }

    public string? ContactPhone { get; set; }

    public string TimeZoneId { get; set; } = string.Empty;

    public bool IsActive { get; set; }
}

public class OperatingHoursDto {
    [EnumDataType(typeof(DayOfWeek))]
    public DayOfWeek DayOfWeek { get; set; }

    public bool IsClosed { get; set; }

    /// <summary>Local branch time, for example 08:00:00. Required unless the day is closed.</summary>
    public TimeOnly? OpenTime { get; set; }

    public TimeOnly? CloseTime { get; set; }
}

public class UpdateOperatingHoursRequest {
    /// <summary>Exactly one entry for each of the 7 days of the week.</summary>
    [Required]
    public List<OperatingHoursDto> Days { get; set; } = new List<OperatingHoursDto>();
}
