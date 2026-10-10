using PickleballSystem.Domain.Enums;

namespace PickleballSystem.Application.Availability;

public enum AvailabilitySlotStatus {
    Available,
    Booked,

    /// <summary>The court is in maintenance or closed, or the slot is already in the past.</summary>
    Unavailable
}

public class AvailabilitySlotDto {
    /// <summary>Branch-local start of the 30-minute slot.</summary>
    public DateTime StartTime { get; set; }

    public DateTime EndTime { get; set; }

    public AvailabilitySlotStatus Status { get; set; }

    /// <summary>Set when the slot is booked.</summary>
    public Guid? BookingId { get; set; }
}

public class CourtAvailabilityDto {
    public Guid CourtId { get; set; }

    public string CourtName { get; set; } = string.Empty;

    public CourtStatus CourtStatus { get; set; }

    public List<AvailabilitySlotDto> Slots { get; set; } = new List<AvailabilitySlotDto>();
}

public class AvailabilityDto {
    public Guid BranchId { get; set; }

    public DateOnly Date { get; set; }

    public string TimeZoneId { get; set; } = string.Empty;

    /// <summary>True when the branch is closed that day or has no operating hours set.</summary>
    public bool IsClosed { get; set; }

    public TimeOnly? OpenTime { get; set; }

    public TimeOnly? CloseTime { get; set; }

    public List<CourtAvailabilityDto> Courts { get; set; } = new List<CourtAvailabilityDto>();
}
