using Microsoft.EntityFrameworkCore;
using VerticalObras.Application.Users;
using VerticalObras.Domain;

namespace VerticalObras.Infrastructure.Persistence;

public sealed class UserRepository(VerticalObrasDbContext dbContext) : IUserRepository
{
    public Task<User?> GetByIdAsync(Guid codeUser, CancellationToken cancellationToken) =>
        dbContext.Users.SingleOrDefaultAsync(user => user.CodeUser == codeUser, cancellationToken);

    public Task<User?> GetByUserNameAsync(string userName, CancellationToken cancellationToken) =>
        dbContext.Users
            .Include(user => user.UserRole)
            .SingleOrDefaultAsync(user => user.UserName == userName.Trim(), cancellationToken);

    public async Task<IReadOnlyList<User>> ListAsync(CancellationToken cancellationToken) =>
        await dbContext.Users.AsNoTracking().OrderBy(user => user.Name).ToListAsync(cancellationToken);

    public Task<bool> ExistsByEmailOrUserNameAsync(string email, string userName, Guid? excludingCodeUser, CancellationToken cancellationToken) =>
        dbContext.Users.AnyAsync(user =>
            (user.Email == email.Trim().ToLower() || user.UserName == userName.Trim()) &&
            (!excludingCodeUser.HasValue || user.CodeUser != excludingCodeUser.Value),
            cancellationToken);

    public Task AddAsync(User user, CancellationToken cancellationToken) => dbContext.Users.AddAsync(user, cancellationToken).AsTask();

    public void Update(User user) => dbContext.Users.Update(user);

    public void Remove(User user) => dbContext.Users.Remove(user);

    public Task SaveChangesAsync(CancellationToken cancellationToken) => dbContext.SaveChangesAsync(cancellationToken);
}
