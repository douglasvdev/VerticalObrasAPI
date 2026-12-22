using System.Security.Cryptography;
using VerticalObras.Domain;

namespace VerticalObras.Application.Users;

public static class PasswordHasher
{
    private const int SaltSize = 16;
    private const int HashSize = 32;
    private const int Iterations = 120_000;

    public static string Hash(string password)
    {
        var salt = RandomNumberGenerator.GetBytes(SaltSize);
        var hash = Rfc2898DeriveBytes.Pbkdf2(
            password,
            salt,
            Iterations,
            HashAlgorithmName.SHA512,
            HashSize);

        return $"PBKDF2-SHA512|{Iterations}|{Convert.ToBase64String(salt)}|{Convert.ToBase64String(hash)}";
    }

    public static bool Verify(string password, string storedHash)
    {
        var parts = storedHash.Split('|');
        if (parts.Length != 4 || parts[0] != "PBKDF2-SHA512" || !int.TryParse(parts[1], out var iterations))
        {
            return false;
        }

        try
        {
            var salt = Convert.FromBase64String(parts[2]);
            var expectedHash = Convert.FromBase64String(parts[3]);
            var actualHash = Rfc2898DeriveBytes.Pbkdf2(
                password,
                salt,
                iterations,
                HashAlgorithmName.SHA512,
                expectedHash.Length);

            return CryptographicOperations.FixedTimeEquals(actualHash, expectedHash);
        }
        catch (FormatException)
        {
            return false;
        }
    }
}

public sealed class UserService(IUserRepository repository) : IUserService
{
    public async Task<AuthenticatedUser?> AuthenticateAsync(string userName, string password, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(userName) || string.IsNullOrWhiteSpace(password))
        {
            return null;
        }

        var user = await repository.GetByUserNameAsync(userName, cancellationToken);
        return user?.UserRole is { IsActive: true } && PasswordHasher.Verify(password, user.PasswordHash)
            ? new AuthenticatedUser(user.CodeUser, user.Name, user.UserName, user.UserRoleId, user.UserRole.Name)
            : null;
    }

    public async Task<UserResponse?> GetByIdAsync(Guid codeUser, CancellationToken cancellationToken)
    {
        var user = await repository.GetByIdAsync(codeUser, cancellationToken);
        return user is null ? null : UserResponse.FromEntity(user);
    }

    public async Task<IReadOnlyList<UserResponse>> ListAsync(CancellationToken cancellationToken)
    {
        var users = await repository.ListAsync(cancellationToken);
        return users.Select(UserResponse.FromEntity).ToArray();
    }

    public async Task<UserResponse> CreateAsync(CreateUserRequest request, CancellationToken cancellationToken)
    {
        Validate(request.Name, request.Email, request.User, request.Password, request.UserRoleId);

        if (await repository.ExistsByEmailOrUserNameAsync(request.Email, request.User, null, cancellationToken))
        {
            throw new DuplicateUserException();
        }

        var user = new User(
            request.Name.Trim(),
            request.Email.Trim().ToLowerInvariant(),
            request.User.Trim(),
            PasswordHasher.Hash(request.Password),
            request.UserRoleId);

        await repository.AddAsync(user, cancellationToken);
        await repository.SaveChangesAsync(cancellationToken);
        return UserResponse.FromEntity(user);
    }

    public async Task<UserResponse?> UpdateAsync(Guid codeUser, UpdateUserRequest request, CancellationToken cancellationToken)
    {
        Validate(request.Name, request.Email, request.User, request.Password, request.UserRoleId, passwordRequired: false);
        var user = await repository.GetByIdAsync(codeUser, cancellationToken);

        if (user is null)
        {
            return null;
        }

        if (await repository.ExistsByEmailOrUserNameAsync(request.Email, request.User, codeUser, cancellationToken))
        {
            throw new DuplicateUserException();
        }

        user.Update(
            request.Name.Trim(),
            request.Email.Trim().ToLowerInvariant(),
            request.User.Trim(),
            request.UserRoleId,
            string.IsNullOrWhiteSpace(request.Password) ? null : PasswordHasher.Hash(request.Password));

        repository.Update(user);
        await repository.SaveChangesAsync(cancellationToken);
        return UserResponse.FromEntity(user);
    }

    public async Task<bool> DeleteAsync(Guid codeUser, CancellationToken cancellationToken)
    {
        var user = await repository.GetByIdAsync(codeUser, cancellationToken);
        if (user is null)
        {
            return false;
        }

        repository.Remove(user);
        await repository.SaveChangesAsync(cancellationToken);
        return true;
    }

    private static void Validate(string name, string email, string userName, string? password, int userRoleId, bool passwordRequired = true)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Length > 150 ||
            string.IsNullOrWhiteSpace(email) || email.Length > 200 ||
            string.IsNullOrWhiteSpace(userName) || userName.Length > 100 ||
            (passwordRequired && string.IsNullOrWhiteSpace(password)) ||
            (!string.IsNullOrWhiteSpace(password) && password.Length < 8) ||
            userRoleId <= 0)
        {
            throw new ArgumentException("Dados do usuário inválidos. Verifique nome, e-mail, usuário, senha e UserRoleId.");
        }
    }
}
