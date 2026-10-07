using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace PickleballSystem.Infrastructure.Persistence;

/// <summary>
/// All DateTime values are stored as UTC and always come back with Kind = Utc.
/// </summary>
public class UtcDateTimeConverter : ValueConverter<DateTime, DateTime>
{
    public UtcDateTimeConverter()
        : base(
            value => value.Kind == DateTimeKind.Local ? value.ToUniversalTime() : value,
            value => DateTime.SpecifyKind(value, DateTimeKind.Utc))
    {
    }
}

public class NullableUtcDateTimeConverter : ValueConverter<DateTime?, DateTime?>
{
    public NullableUtcDateTimeConverter()
        : base(
            value => value.HasValue && value.Value.Kind == DateTimeKind.Local
                ? (DateTime?)value.Value.ToUniversalTime()
                : value,
            value => value.HasValue
                ? (DateTime?)DateTime.SpecifyKind(value.Value, DateTimeKind.Utc)
                : value)
    {
    }
}
