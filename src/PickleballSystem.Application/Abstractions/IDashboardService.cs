using PickleballSystem.Application.Common;
using PickleballSystem.Application.Dashboard;

namespace PickleballSystem.Application.Abstractions;

public interface IDashboardService {
    Task<Result<DashboardDto>> GetDashboardAsync(DashboardRequest request, CancellationToken cancellationToken);
}
