using Microsoft.AspNetCore.Mvc;
using PickleballSystem.Api.Authorization;
using PickleballSystem.Application.Abstractions;
using PickleballSystem.Application.Common;
using PickleballSystem.Application.Customers;
using PickleballSystem.Domain.Constants;

namespace PickleballSystem.Api.Controllers;

[Route("api/customers")]
public class CustomersController : ApiControllerBase {
    private readonly ICustomerService _customerService;

    public CustomersController(ICustomerService customerService) {
        _customerService = customerService;
    }

    /// <summary>Searches customers with paging. Leave Search empty to list everyone.</summary>
    [HttpGet]
    [HasPermission(Permissions.Customer.View)]
    public async Task<ActionResult<PagedResult<CustomerDto>>> SearchCustomers([FromQuery] CustomerSearchRequest request, CancellationToken cancellationToken) {
        var result = await _customerService.SearchAsync(request, cancellationToken);
        return Ok(result);
    }

    [HttpGet("{id:guid}")]
    [HasPermission(Permissions.Customer.View)]
    public async Task<ActionResult<CustomerDto>> GetCustomer(Guid id, CancellationToken cancellationToken) {
        var result = await _customerService.GetCustomerAsync(id, cancellationToken);
        return ToActionResult(result);
    }

    [HttpPost]
    [HasPermission(Permissions.Customer.Create)]
    public async Task<ActionResult<CustomerDto>> CreateCustomer(CreateCustomerRequest request, CancellationToken cancellationToken) {
        var result = await _customerService.CreateCustomerAsync(request, cancellationToken);
        if (!result.Succeeded) {
            return ToErrorResponse(result);
        }
        return CreatedAtAction(nameof(GetCustomer), new { id = result.Value!.Id }, result.Value);
    }

    [HttpPut("{id:guid}")]
    [HasPermission(Permissions.Customer.Edit)]
    public async Task<ActionResult<CustomerDto>> UpdateCustomer(Guid id, UpdateCustomerRequest request, CancellationToken cancellationToken) {
        var result = await _customerService.UpdateCustomerAsync(id, request, cancellationToken);
        return ToActionResult(result);
    }
}
