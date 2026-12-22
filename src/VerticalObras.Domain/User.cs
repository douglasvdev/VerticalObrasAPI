namespace VerticalObras.Domain;

public sealed class User
{
    private User()
    {
    }

    public User(string name, string email, string userName, string passwordHash, int userRoleId)
    {
        CodeUser = Guid.NewGuid();
        Name = name;
        Email = email;
        UserName = userName;
        PasswordHash = passwordHash;
        UserRoleId = userRoleId;
        CreatedAt = DateTime.UtcNow;
    }

    public Guid CodeUser { get; private set; }
    public string? Name { get; private set; } = string.Empty;
    public string? Email { get; private set; } = string.Empty;
    public string? UserName { get; private set; } = string.Empty;
    public string? PasswordHash { get; private set; } = string.Empty;
    public int UserRoleId { get; private set; }
    public UserRole? UserRole { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? UpdatedAt { get; private set; }

    public void Update(string name, string email, string userName, int userRoleId, string? passwordHash = null)
    {
        Name = name;
        Email = email;
        UserName = userName;
        UserRoleId = userRoleId;
        UpdatedAt = DateTime.UtcNow;

        if (!string.IsNullOrWhiteSpace(passwordHash))
        {
            PasswordHash = passwordHash;
        }
    }
}
