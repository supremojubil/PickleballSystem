using PickleballSystem.Application.Common;
using PickleballSystem.Application.Reports;

namespace PickleballSystem.Application.Abstractions;

public interface IReportService {
    Task<Result<SalesReportDto>> GetSalesReportAsync(SalesReportRequest request, CancellationToken cancellationToken);
    Task<Result<BookingReportDto>> GetBookingReportAsync(BookingReportRequest request, CancellationToken cancellationToken);
    Task<Result<TopCustomersReportDto>> GetTopCustomersAsync(TopCustomersRequest request, CancellationToken cancellationToken);
}
