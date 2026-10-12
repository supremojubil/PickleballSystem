using Microsoft.AspNetCore.Mvc;
using PickleballSystem.Api.Authorization;
using PickleballSystem.Application.Abstractions;
using PickleballSystem.Application.Common;
using PickleballSystem.Application.Payments;
using PickleballSystem.Domain.Constants;

namespace PickleballSystem.Api.Controllers;

[Route("api/payments")]
public class PaymentsController : ApiControllerBase {
    private readonly IPaymentService _paymentService;

    public PaymentsController(IPaymentService paymentService) {
        _paymentService = paymentService;
    }

    [HttpGet]
    [HasPermission(Permissions.Payment.View)]
    public async Task<ActionResult<PagedResult<PaymentDto>>> SearchPayments([FromQuery] PaymentSearchRequest request, CancellationToken cancellationToken) {
        var result = await _paymentService.SearchAsync(request, cancellationToken);
        return Ok(result);
    }

    [HttpGet("{id:guid}")]
    [HasPermission(Permissions.Payment.View)]
    public async Task<ActionResult<PaymentDto>> GetPayment(Guid id, CancellationToken cancellationToken) {
        var result = await _paymentService.GetPaymentAsync(id, cancellationToken);
        return ToActionResult(result);
    }

    /// <summary>
    /// Records a payment for a booking. The amount may not exceed the balance due.
    /// Send an idempotencyKey to make retries safe.
    /// </summary>
    [HttpPost]
    [HasPermission(Permissions.Payment.Create)]
    public async Task<ActionResult<PaymentDto>> RecordPayment(CreatePaymentRequest request, CancellationToken cancellationToken) {
        var result = await _paymentService.RecordPaymentAsync(request, cancellationToken);
        if (!result.Succeeded) {
            return ToErrorResponse(result);
        }
        return CreatedAtAction(nameof(GetPayment), new { id = result.Value!.Id }, result.Value);
    }

    /// <summary>Marks a pending payment as received (assigns the receipt).</summary>
    [HttpPost("{id:guid}/confirm")]
    [HasPermission(Permissions.Payment.Create)]
    public async Task<ActionResult<PaymentDto>> ConfirmPayment(Guid id, ConfirmPaymentRequest request, CancellationToken cancellationToken) {
        var result = await _paymentService.ConfirmPaymentAsync(id, request, cancellationToken);
        return ToActionResult(result);
    }

    [HttpPost("{id:guid}/fail")]
    [HasPermission(Permissions.Payment.Create)]
    public async Task<ActionResult<PaymentDto>> FailPayment(Guid id, CancellationToken cancellationToken) {
        var result = await _paymentService.FailPaymentAsync(id, cancellationToken);
        return ToActionResult(result);
    }

    [HttpPost("{id:guid}/cancel")]
    [HasPermission(Permissions.Payment.Create)]
    public async Task<ActionResult<PaymentDto>> CancelPayment(Guid id, CancellationToken cancellationToken) {
        var result = await _paymentService.CancelPaymentAsync(id, cancellationToken);
        return ToActionResult(result);
    }

    /// <summary>
    /// Records a full or partial refund. The original payment is kept; it becomes
    /// "Refunded" only when everything has been returned.
    /// </summary>
    [HttpPost("{id:guid}/refund")]
    [HasPermission(Permissions.Payment.Refund)]
    public async Task<ActionResult<PaymentDto>> RefundPayment(Guid id, RefundPaymentRequest request, CancellationToken cancellationToken) {
        var result = await _paymentService.RefundPaymentAsync(id, request, cancellationToken);
        return ToActionResult(result);
    }
}
