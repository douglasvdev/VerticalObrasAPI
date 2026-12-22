using VerticalObras.Domain;

namespace VerticalObras.Application.Users;

public sealed record CreateUserRequest(
    string Name,
    string Email,
    string User,
    string Password,
    int UserRoleId);

public sealed record LoginRequest(string? User, string? Password);

public sealed record AuthenticatedUser(Guid CodeUser, string Name, string User, int UserRoleId, string RoleName);

public sealed record UpdateUserRequest(
    string Name,
    string Email,
    string User,
    string? Password,
    int UserRoleId);

public sealed record UserResponse(
    Guid CodeUser,
    string Name,
    string Email,
    string User,
    int UserRoleId,
    DateTime CreatedAt,
    DateTime? UpdatedAt)
{
    public static UserResponse FromEntity(User user) => new(
        user.CodeUser,
        user.Name,
        user.Email,
        user.UserName,
        user.UserRoleId,
        user.CreatedAt,
        user.UpdatedAt);
}

public interface IUserRepository
{
    Task<User?> GetByIdAsync(Guid codeUser, CancellationToken cancellationToken);
    Task<User?> GetByUserNameAsync(string userName, CancellationToken cancellationToken);
    Task<IReadOnlyList<User>> ListAsync(CancellationToken cancellationToken);
    Task<bool> ExistsByEmailOrUserNameAsync(string email, string userName, Guid? excludingCodeUser, CancellationToken cancellationToken);
    Task AddAsync(User user, CancellationToken cancellationToken);
    void Update(User user);
    void Remove(User user);
    Task SaveChangesAsync(CancellationToken cancellationToken);
}

public interface IUserService
{
    Task<AuthenticatedUser?> AuthenticateAsync(string userName, string password, CancellationToken cancellationToken);
    Task<UserResponse?> GetByIdAsync(Guid codeUser, CancellationToken cancellationToken);
    Task<IReadOnlyList<UserResponse>> ListAsync(CancellationToken cancellationToken);
    Task<UserResponse> CreateAsync(CreateUserRequest request, CancellationToken cancellationToken);
    Task<UserResponse?> UpdateAsync(Guid codeUser, UpdateUserRequest request, CancellationToken cancellationToken);
    Task<bool> DeleteAsync(Guid codeUser, CancellationToken cancellationToken);
}

public sealed class DuplicateUserException : Exception
{
    public DuplicateUserException()
        : base("Já existe um usuário com o mesmo e-mail ou nome de usuário.")
    {
    }
}
