using PickleballSystem.Application.Auth;
using PickleballSystem.Application.Common;

namespace PickleballSystem.Application.Abstractions;

public interface IAuthService
{
    /// <summary>
    /// Onboards a new pickleball business: creates the organization, a default
    /// "Main Branch" and the owner account, then signs the owner in.
    /// </summary>
    Task<Result<AuthResponse>> RegisterOrganizationAsync(
        RegisterOrganizationRequest request,
        CancellationToken cancellationToken);

    Task<Result<AuthResponse>> LoginAsync(
        LoginRequest request,
        CancellationToken cancellationToken);
}
