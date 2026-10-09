using PickleballSystem.Application.Common;
using PickleballSystem.Application.Pricing;

namespace PickleballSystem.Application.Abstractions;

/// <summary>
/// Determines the price of a court for a period. The Booking module will call this
/// instead of implementing its own pricing.
/// </summary>
public interface IPricingService {
    Task<Result<PriceQuoteDto>> GetQuoteAsync(PriceQuoteRequest request, CancellationToken cancellationToken);
}
