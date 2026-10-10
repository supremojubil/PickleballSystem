using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using PickleballSystem.Application.Abstractions;
using PickleballSystem.Application.Common;
using PickleballSystem.Application.Customers;
using PickleballSystem.Domain.Entities;
using PickleballSystem.Domain.Enums;
using PickleballSystem.Infrastructure.Persistence;

namespace PickleballSystem.Infrastructure.Services;

public class CustomerService : ICustomerService {
    private const int MaxCodeAttempts = 3;
    private const int MaxSearchTerms = 5;

    private readonly AppDbContext _dbContext;
    private readonly ITenantContext _tenantContext;
    private readonly ILogger<CustomerService> _logger;

    public CustomerService(
        AppDbContext dbContext,
        ITenantContext tenantContext,
        ILogger<CustomerService> logger) {
        _dbContext = dbContext;
        _tenantContext = tenantContext;
        _logger = logger;
    }

    public async Task<PagedResult<CustomerDto>> SearchAsync(CustomerSearchRequest request, CancellationToken cancellationToken) {
        IQueryable<Customer> query = _dbContext.Customers.AsNoTracking();
        if (request.Status.HasValue) {
            var status = request.Status.Value;
            query = query.Where(customer => customer.Status == status);
        }
        if (!string.IsNullOrWhiteSpace(request.Search)) {
            var terms = request.Search
                .Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Take(MaxSearchTerms);

            // Every word must match at least one field.
            foreach (var term in terms) {
                var currentTerm = term;

                query = query.Where(customer =>
                    customer.CustomerCode.Contains(currentTerm)
                    || customer.FirstName.Contains(currentTerm)
                    || customer.LastName.Contains(currentTerm)
                    || customer.ContactNumber.Contains(currentTerm)
                    || (customer.Email != null && customer.Email.Contains(currentTerm)));
            }
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var customers = await query
            .OrderBy(customer => customer.LastName)
            .ThenBy(customer => customer.FirstName)
            .ThenBy(customer => customer.CustomerNumber)
            .Skip((request.Page - 1) * request.PageSize)
            .Take(request.PageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<CustomerDto> {
            Items = customers.Select(ToDto).ToList(),
            Page = request.Page,
            PageSize = request.PageSize,
            TotalCount = totalCount
        };
    }

    public async Task<Result<CustomerDto>> GetCustomerAsync(Guid customerId, CancellationToken cancellationToken) {
        var customer = await _dbContext.Customers.AsNoTracking().FirstOrDefaultAsync(item => item.Id == customerId, cancellationToken);
        if (customer is null) {
            return Result<CustomerDto>.NotFound("Customer not found.");
        }
        return Result<CustomerDto>.Ok(ToDto(customer));
    }

    public async Task<Result<CustomerDto>> CreateCustomerAsync(CreateCustomerRequest request, CancellationToken cancellationToken) {
        var organizationId = _tenantContext.OrganizationId;
        if (organizationId is null) {
            return Result<CustomerDto>.Invalid(
                "Customers can only be created by a user that belongs to an organization.");
        }

        var email = NormalizeEmail(request.Email);

        if (email is not null) {
            var emailExists = await _dbContext.Customers.AnyAsync(customer => customer.Email == email, cancellationToken);
            if (emailExists) {
                return Result<CustomerDto>.Conflict("A customer with this email already exists.");
            }
        }

        // The next number is "highest + 1". If two requests pick the same number at the
        // same moment, the unique index rejects one of them and it simply tries again.
        for (var attempt = 1; attempt <= MaxCodeAttempts; attempt++) {
            var lastNumber = await _dbContext.Customers.MaxAsync(customer => (int?)customer.CustomerNumber, cancellationToken) ?? 0;
            var number = lastNumber + 1;
            var newCustomer = new Customer {
                OrganizationId = organizationId.Value,
                CustomerNumber = number,
                CustomerCode = FormatCode(number),
                FirstName = request.FirstName.Trim(),
                LastName = request.LastName.Trim(),
                ContactNumber = request.ContactNumber.Trim(),
                Email = email,
                Address = Clean(request.Address),
                Notes = Clean(request.Notes),
                Status = CustomerStatus.Active
            };

            _dbContext.Customers.Add(newCustomer);

            try {
                await _dbContext.SaveChangesAsync(cancellationToken);
                return Result<CustomerDto>.Ok(ToDto(newCustomer));
            }
            catch (DbUpdateException exception) {
                _dbContext.Entry(newCustomer).State = EntityState.Detached;
                _logger.LogWarning(
                    exception,
                    "Customer save failed on attempt {Attempt} with number {Number}.",
                    attempt,
                    number);
            }
        }

        return Result<CustomerDto>.Conflict("The customer could not be saved. Please try again.");
    }

    public async Task<Result<CustomerDto>> UpdateCustomerAsync(Guid customerId, UpdateCustomerRequest request, CancellationToken cancellationToken) {
        var customer = await _dbContext.Customers.FirstOrDefaultAsync(item => item.Id == customerId, cancellationToken);
        if (customer is null) {
            return Result<CustomerDto>.NotFound("Customer not found.");
        }
        var email = NormalizeEmail(request.Email);

        if (email is not null) {
            var emailExists = await _dbContext.Customers.AnyAsync(item => item.Email == email && item.Id != customerId, cancellationToken);
            if (emailExists) {
                return Result<CustomerDto>.Conflict("A customer with this email already exists.");
            }
        }

        customer.FirstName = request.FirstName.Trim();
        customer.LastName = request.LastName.Trim();
        customer.ContactNumber = request.ContactNumber.Trim();
        customer.Email = email;
        customer.Address = Clean(request.Address);
        customer.Notes = Clean(request.Notes);
        customer.Status = request.Status;

        try {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) {
            _logger.LogWarning(exception, "Could not update customer {CustomerId}.", customerId);
            return Result<CustomerDto>.Conflict("A customer with this email already exists.");
        }

        return Result<CustomerDto>.Ok(ToDto(customer));
    }

    private static string FormatCode(int number) {
        return $"C-{number:D6}";
    }

    private static string? NormalizeEmail(string? email) {
        return string.IsNullOrWhiteSpace(email) ? null : email.Trim().ToLowerInvariant();
    }

    private static string? Clean(string? value) {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    private static CustomerDto ToDto(Customer customer) {
        return new CustomerDto {
            Id = customer.Id,
            CustomerCode = customer.CustomerCode,
            FirstName = customer.FirstName,
            LastName = customer.LastName,
            FullName = $"{customer.FirstName} {customer.LastName}",
            ContactNumber = customer.ContactNumber,
            Email = customer.Email,
            Address = customer.Address,
            Notes = customer.Notes,
            Status = customer.Status,
            RegisteredAtUtc = customer.CreatedAtUtc
        };
    }
}
