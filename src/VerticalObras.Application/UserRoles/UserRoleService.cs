using VerticalObras.Domain;

namespace VerticalObras.Application.UserRoles;

public sealed class UserRoleService(IUserRoleRepository repository) : IUserRoleService
{
    public async Task<UserRoleResponse?> GetByIdAsync(int userRoleId, CancellationToken cancellationToken)
    {
        var role = await repository.GetByIdAsync(userRoleId, cancellationToken);
        return role is null ? null : UserRoleResponse.FromEntity(role);
    }

    public async Task<IReadOnlyList<UserRoleResponse>> ListAsync(CancellationToken cancellationToken)
    {
        var roles = await repository.ListAsync(cancellationToken);
        return roles.Select(UserRoleResponse.FromEntity).ToArray();
    }

    public async Task<UserRoleResponse> CreateAsync(CreateUserRoleRequest request, CancellationToken cancellationToken)
    {
        Validate(request.Name);

        if (await repository.ExistsByNameAsync(request.Name, null, cancellationToken))
        {
            throw new DuplicateUserRoleException();
        }

        var role = new UserRole(request.Name.Trim(), request.Description?.Trim());
        await repository.AddAsync(role, cancellationToken);
        await repository.SaveChangesAsync(cancellationToken);
        return UserRoleResponse.FromEntity(role);
    }

    public async Task<UserRoleResponse?> UpdateAsync(int userRoleId, UpdateUserRoleRequest request, CancellationToken cancellationToken)
    {
        Validate(request.Name);
        var role = await repository.GetByIdAsync(userRoleId, cancellationToken);
        if (role is null)
        {
            return null;
        }

        if (await repository.ExistsByNameAsync(request.Name, userRoleId, cancellationToken))
        {
            throw new DuplicateUserRoleException();
        }

        role.Update(request.Name.Trim(), request.Description?.Trim(), request.IsActive);
        repository.Update(role);
        await repository.SaveChangesAsync(cancellationToken);
        return UserRoleResponse.FromEntity(role);
    }

    public async Task<bool> DeactivateAsync(int userRoleId, CancellationToken cancellationToken)
    {
        var role = await repository.GetByIdAsync(userRoleId, cancellationToken);
        if (role is null)
        {
            return false;
        }

        role.Update(role.Name, role.Description, false);
        repository.Update(role);
        await repository.SaveChangesAsync(cancellationToken);
        return true;
    }

    private static void Validate(string name)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Trim().Length > 100)
        {
            throw new ArgumentException("O nome do perfil é obrigatório e deve ter no máximo 100 caracteres.");
        }
    }
}
