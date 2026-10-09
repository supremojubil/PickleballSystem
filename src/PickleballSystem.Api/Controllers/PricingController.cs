using Microsoft.AspNetCore.Mvc;
using PickleballSystem.Api.Authorization;
using PickleballSystem.Application.Abstractions;
using PickleballSystem.Application.Pricing;
using PickleballSystem.Domain.Constants;

namespace PickleballSystem.Api.Controllers;

[Route("api/pricing")]
public class PricingController : ApiControllerBase {
    private readonly IPricingService _pricingService;

    public PricingController(IPricingService pricingService) {
        _pricingService = pricingService;
    }

    /// <summary>Calculates the price of a court for a period using the configured rates.</summary>
    [HttpPost("quote")]
    [HasPermission(Permissions.CourtRate.View)]
    public async Task<ActionResult<PriceQuoteDto>> GetQuote(PriceQuoteRequest request, CancellationToken cancellationToken) {
        var result = await _pricingService.GetQuoteAsync(request, cancellationToken);
        return ToActionResult(result);
    }
}
