using System.ComponentModel.DataAnnotations;
using PickleballSystem.Domain.Enums;

namespace PickleballSystem.Application.Customers;

public class CreateCustomerRequest {
    [Required]
    [StringLength(75, MinimumLength = 1)]
    public string FirstName { get; set; } = string.Empty;

    [Required]
    [StringLength(75, MinimumLength = 1)]
    public string LastName { get; set; } = string.Empty;

    [Required]
    [Phone]
    [StringLength(30)]
    public string ContactNumber { get; set; } = string.Empty;

    [EmailAddress]
    [StringLength(256)]
    public string? Email { get; set; }

    [StringLength(500)]
    public string? Address { get; set; }

    [StringLength(500)]
    public string? Notes { get; set; }
}

public class UpdateCustomerRequest {
    [Required]
    [StringLength(75, MinimumLength = 1)]
    public string FirstName { get; set; } = string.Empty;

    [Required]
    [StringLength(75, MinimumLength = 1)]
    public string LastName { get; set; } = string.Empty;

    [Required]
    [Phone]
    [StringLength(30)]
    public string ContactNumber { get; set; } = string.Empty;

    [EmailAddress]
    [StringLength(256)]
    public string? Email { get; set; }

    [StringLength(500)]
    public string? Address { get; set; }

    [StringLength(500)]
    public string? Notes { get; set; }

    [EnumDataType(typeof(CustomerStatus))]
    public CustomerStatus Status { get; set; } = CustomerStatus.Active;
}

public class CustomerSearchRequest {
    /// <summary>
    /// Matches customer code, first name, last name, contact number or email.
    /// Several words must all match (for example "juan cruz").
    /// </summary>
    [StringLength(100)]
    public string? Search { get; set; }

    public CustomerStatus? Status { get; set; }

    [Range(1, 100000)]
    public int Page { get; set; } = 1;

    [Range(1, 100)]
    public int PageSize { get; set; } = 25;
}

public class CustomerDto {
    public Guid Id { get; set; }

    public string CustomerCode { get; set; } = string.Empty;

    public string FirstName { get; set; } = string.Empty;

    public string LastName { get; set; } = string.Empty;

    public string FullName { get; set; } = string.Empty;

    public string ContactNumber { get; set; } = string.Empty;

    public string? Email { get; set; }

    public string? Address { get; set; }

    public string? Notes { get; set; }

    public CustomerStatus Status { get; set; }

    public DateTime RegisteredAtUtc { get; set; }
}
