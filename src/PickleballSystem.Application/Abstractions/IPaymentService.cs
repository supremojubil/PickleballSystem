using PickleballSystem.Application.Common;
using PickleballSystem.Application.Payments;

namespace PickleballSystem.Application.Abstractions;

public interface IPaymentService {
    Task<PagedResult<PaymentDto>> SearchAsync(PaymentSearchRequest request, CancellationToken cancellationToken);
    Task<Result<PaymentDto>> GetPaymentAsync(Guid paymentId, CancellationToken cancellationToken);
    Task<Result<PaymentDto>> RecordPaymentAsync(CreatePaymentRequest request, CancellationToken cancellationToken);
    Task<Result<PaymentDto>> ConfirmPaymentAsync(Guid paymentId, ConfirmPaymentRequest request, CancellationToken cancellationToken);
    Task<Result<PaymentDto>> FailPaymentAsync(Guid paymentId, CancellationToken cancellationToken);
    Task<Result<PaymentDto>> CancelPaymentAsync(Guid paymentId, CancellationToken cancellationToken);
    Task<Result<PaymentDto>> RefundPaymentAsync(Guid paymentId, RefundPaymentRequest request, CancellationToken cancellationToken);
}
