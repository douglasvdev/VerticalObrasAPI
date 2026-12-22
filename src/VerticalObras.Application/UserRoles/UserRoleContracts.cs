using VerticalObras.Domain;

namespace VerticalObras.Application.UserRoles;

public sealed record CreateUserRoleRequest(string Name, string? Description);

public sealed record UpdateUserRoleRequest(string Name, string? Description, bool IsActive);

public sealed record UserRoleResponse(
    int UserRoleId,
    string Name,
    string? Description,
    bool IsActive,
    DateTime CreatedAt,
    DateTime? UpdatedAt)
{
    public static UserRoleResponse FromEntity(UserRole role) => new(
        role.UserRoleId,
        role.Name,
        role.Description,
        role.IsActive,
        role.CreatedAt,
        role.UpdatedAt);
}

public interface IUserRoleRepository
{
    Task<UserRole?> GetByIdAsync(int userRoleId, CancellationToken cancellationToken);
    Task<IReadOnlyList<UserRole>> ListAsync(CancellationToken cancellationToken);
    Task<bool> ExistsByNameAsync(string name, int? excludingUserRoleId, CancellationToken cancellationToken);
    Task AddAsync(UserRole role, CancellationToken cancellationToken);
    void Update(UserRole role);
    Task SaveChangesAsync(CancellationToken cancellationToken);
}

public interface IUserRoleService
{
    Task<UserRoleResponse?> GetByIdAsync(int userRoleId, CancellationToken cancellationToken);
    Task<IReadOnlyList<UserRoleResponse>> ListAsync(CancellationToken cancellationToken);
    Task<UserRoleResponse> CreateAsync(CreateUserRoleRequest request, CancellationToken cancellationToken);
    Task<UserRoleResponse?> UpdateAsync(int userRoleId, UpdateUserRoleRequest request, CancellationToken cancellationToken);
    Task<bool> DeactivateAsync(int userRoleId, CancellationToken cancellationToken);
}

public sealed class DuplicateUserRoleException : Exception
{
    public DuplicateUserRoleException()
        : base("Já existe um perfil com este nome.")
    {
    }
}
