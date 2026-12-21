using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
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
var clientSettings = builder.Configuration.GetSection("Authentication:Client").Get<ClientSettings>()
    ?? throw new InvalidOperationException("A configuração Authentication:Client é obrigatória.");

ValidateSettings(jwtSettings, clientSettings);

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

app.MapPost("/auth/token", (TokenRequest request) =>
{
    if (!IsValidClient(request, clientSettings))
    {
        return Results.Unauthorized();
    }

    var expiresAt = DateTime.UtcNow.AddMinutes(jwtSettings.ExpirationMinutes);
    var claims = new[]
    {
        new Claim(JwtRegisteredClaimNames.Sub, request.ClientId),
        new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
        new Claim("scope", "api")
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

var summaries = new[]
{
    "Freezing", "Bracing", "Chilly", "Cool", "Mild", "Warm", "Balmy", "Hot", "Sweltering", "Scorching"
};

app.MapGet("/weatherforecast", () =>
{
    var forecast =  Enumerable.Range(1, 5).Select(index =>
        new WeatherForecast
        (
            DateOnly.FromDateTime(DateTime.Now.AddDays(index)),
            Random.Shared.Next(-20, 55),
            summaries[Random.Shared.Next(summaries.Length)]
        ))
        .ToArray();
    return forecast;
})
.WithName("GetWeatherForecast")
.RequireAuthorization();

app.Run();

static bool IsValidClient(TokenRequest request, ClientSettings settings)
{
    var clientIdMatches = CryptographicOperations.FixedTimeEquals(
        Encoding.UTF8.GetBytes(request.ClientId ?? string.Empty),
        Encoding.UTF8.GetBytes(settings.ClientId));
    var clientSecretMatches = CryptographicOperations.FixedTimeEquals(
        Encoding.UTF8.GetBytes(request.ClientSecret ?? string.Empty),
        Encoding.UTF8.GetBytes(settings.ClientSecret));

    return clientIdMatches && clientSecretMatches;
}

static void ValidateSettings(JwtSettings jwtSettings, ClientSettings clientSettings)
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

    if (string.IsNullOrWhiteSpace(clientSettings.ClientId) || string.IsNullOrWhiteSpace(clientSettings.ClientSecret))
    {
        throw new InvalidOperationException("Authentication:Client:ClientId e Authentication:Client:ClientSecret são obrigatórios.");
    }
}

sealed record JwtSettings
{
    public string Issuer { get; init; } = string.Empty;
    public string Audience { get; init; } = string.Empty;
    public int ExpirationMinutes { get; init; } = 15;
    public string SigningKey { get; init; } = string.Empty;
}

sealed record ClientSettings
{
    public string ClientId { get; init; } = string.Empty;
    public string ClientSecret { get; init; } = string.Empty;
}

sealed record TokenRequest(string? ClientId, string? ClientSecret);

sealed record TokenResponse(string AccessToken, string TokenType, int ExpiresIn);

record WeatherForecast(DateOnly Date, int TemperatureC, string? Summary)
{
    public int TemperatureF => 32 + (int)(TemperatureC / 0.5556);
}
