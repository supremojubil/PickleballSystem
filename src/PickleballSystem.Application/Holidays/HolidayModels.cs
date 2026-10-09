using System.ComponentModel.DataAnnotations;

namespace PickleballSystem.Application.Holidays;

public class CreateHolidayRequest {
    /// <summary>Leave empty to apply the holiday to every branch of the organization.</summary>
    public Guid? BranchId { get; set; }

    [Required]
    [StringLength(100, MinimumLength = 1)]
    public string Name { get; set; } = string.Empty;

    [Required]
    public DateOnly? Date { get; set; }
}

public class HolidayDto {
    public Guid Id { get; set; }

    public Guid? BranchId { get; set; }

    public string Name { get; set; } = string.Empty;

    public DateOnly Date { get; set; }
}
