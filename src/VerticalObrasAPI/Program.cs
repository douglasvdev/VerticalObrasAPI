using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using VerticalObras.Application.Users;
using VerticalObras.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();
builder.Services.AddControllers();

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("A connection string DefaultConnection é obrigatória.");
builder.Services.AddInfrastructure(connectionString);

var jwtSettings = builder.Configuration.GetSection("Authentication:Jwt").Get<JwtSettings>()
    ?? throw new InvalidOperationException("A configuração Authentication:Jwt é obrigatória.");

ValidateSettings(jwtSettings);

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwtSettings.Issuer,
            ValidateAudience = true,
            ValidAudience = jwtSettings.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSettings.SigningKey)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30)
        };
    });
builder.Services.AddAuthorization();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.MapPost("/auth/login", async (LoginRequest request, IUserService userService) =>
{
    var user = await userService.AuthenticateAsync(
        request.User ?? string.Empty,
        request.Password ?? string.Empty,
        CancellationToken.None);

    if (user is null)
    {
        return Results.Unauthorized();
    }

    var expiresAt = DateTime.UtcNow.AddMinutes(jwtSettings.ExpirationMinutes);
    var claims = new[]
    {
        new Claim(JwtRegisteredClaimNames.Sub, user.CodeUser.ToString()),
        new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
        new Claim(ClaimTypes.NameIdentifier, user.CodeUser.ToString()),
        new Claim(ClaimTypes.Name, user.User),
        new Claim(ClaimTypes.GivenName, user.Name),
        new Claim(ClaimTypes.Role, user.RoleName),
        new Claim("UserRoleId", user.UserRoleId.ToString())
    };
    var credentials = new SigningCredentials(
        new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSettings.SigningKey)),
        SecurityAlgorithms.HmacSha256);
    var token = new JwtSecurityToken(
        issuer: jwtSettings.Issuer,
        audience: jwtSettings.Audience,
        claims: claims,
        expires: expiresAt,
        signingCredentials: credentials);

    return Results.Ok(new TokenResponse(
        new JwtSecurityTokenHandler().WriteToken(token),
        "Bearer",
        (int)TimeSpan.FromMinutes(jwtSettings.ExpirationMinutes).TotalSeconds));
}).AllowAnonymous();

app.Run();

static void ValidateSettings(JwtSettings jwtSettings)
{
    if (string.IsNullOrWhiteSpace(jwtSettings.Issuer) || string.IsNullOrWhiteSpace(jwtSettings.Audience))
    {
        throw new InvalidOperationException("Authentication:Jwt:Issuer e Authentication:Jwt:Audience são obrigatórios.");
    }

    if (string.IsNullOrWhiteSpace(jwtSettings.SigningKey) || Encoding.UTF8.GetByteCount(jwtSettings.SigningKey) < 32)
    {
        throw new InvalidOperationException("Authentication:Jwt:SigningKey deve ter pelo menos 32 bytes.");
    }

    if (jwtSettings.ExpirationMinutes is < 1 or > 60)
    {
        throw new InvalidOperationException("Authentication:Jwt:ExpirationMinutes deve estar entre 1 e 60.");
    }

}

sealed record JwtSettings
{
    public string Issuer { get; init; } = string.Empty;
    public string Audience { get; init; } = string.Empty;
    public int ExpirationMinutes { get; init; } = 15;
    public string SigningKey { get; init; } = string.Empty;
}

sealed record TokenResponse(string AccessToken, string TokenType, int ExpiresIn);
