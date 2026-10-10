using PickleballSystem.Application.Common;
using PickleballSystem.Application.Customers;

namespace PickleballSystem.Application.Abstractions;

public interface ICustomerService {
    Task<PagedResult<CustomerDto>> SearchAsync(CustomerSearchRequest request, CancellationToken cancellationToken);
    Task<Result<CustomerDto>> GetCustomerAsync(Guid customerId, CancellationToken cancellationToken);
    Task<Result<CustomerDto>> CreateCustomerAsync(CreateCustomerRequest request, CancellationToken cancellationToken);
    Task<Result<CustomerDto>> UpdateCustomerAsync(Guid customerId, UpdateCustomerRequest request, CancellationToken cancellationToken);
}
