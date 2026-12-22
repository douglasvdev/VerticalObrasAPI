using Microsoft.EntityFrameworkCore;
using VerticalObras.Application.UserRoles;
using VerticalObras.Domain;

namespace VerticalObras.Infrastructure.Persistence;

public sealed class UserRoleRepository(VerticalObrasDbContext dbContext) : IUserRoleRepository
{
    public Task<UserRole?> GetByIdAsync(int userRoleId, CancellationToken cancellationToken) =>
        dbContext.UserRoles.SingleOrDefaultAsync(role => role.UserRoleId == userRoleId, cancellationToken);

    public async Task<IReadOnlyList<UserRole>> ListAsync(CancellationToken cancellationToken) =>
        await dbContext.UserRoles.AsNoTracking().OrderBy(role => role.Name).ToListAsync(cancellationToken);

    public Task<bool> ExistsByNameAsync(string name, int? excludingUserRoleId, CancellationToken cancellationToken) =>
        dbContext.UserRoles.AnyAsync(role =>
            role.Name == name.Trim() &&
            (!excludingUserRoleId.HasValue || role.UserRoleId != excludingUserRoleId.Value),
            cancellationToken);

    public Task AddAsync(UserRole role, CancellationToken cancellationToken) =>
        dbContext.UserRoles.AddAsync(role, cancellationToken).AsTask();

    public void Update(UserRole role) => dbContext.UserRoles.Update(role);

    public Task SaveChangesAsync(CancellationToken cancellationToken) => dbContext.SaveChangesAsync(cancellationToken);
}
