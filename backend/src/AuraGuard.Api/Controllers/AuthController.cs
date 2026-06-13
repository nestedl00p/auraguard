using AuraGuard.Api.Auth;
using AuraGuard.Api.Contracts;
using AuraGuard.Api.Data;
using AuraGuard.Api.Domain;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AuraGuard.Api.Controllers;

[ApiController]
[Route("auth")]
public class AuthController(AppDbContext db, TokenService tokens) : ControllerBase
{
    [HttpPost("register")]
    public async Task<ActionResult<AuthResponse>> Register(RegisterRequest request, CancellationToken ct)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        if (await db.Users.IgnoreQueryFilters().AnyAsync(u => u.Email == email && u.DeletedAt == null, ct))
        {
            return Conflict(new { error = "An account with this email already exists." });
        }

        var user = new User
        {
            Id = Guid.NewGuid(),
            Email = email,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password),
            Timezone = request.Timezone ?? "UTC",
            CreatedAt = DateTimeOffset.UtcNow,
            Settings = new UserSettings(),
            Subscription = new Subscription
            {
                Id = Guid.NewGuid(),
                CreatedAt = DateTimeOffset.UtcNow,
                // Every new account gets a 7-day premium trial.
                TrialEndsAt = DateTimeOffset.UtcNow.AddDays(7),
            },
        };
        db.Users.Add(user);

        var (rawRefresh, refreshEntity) = tokens.CreateRefreshToken(user.Id);
        db.RefreshTokens.Add(refreshEntity);
        await db.SaveChangesAsync(ct);

        return Ok(BuildResponse(user, rawRefresh));
    }

    [HttpPost("login")]
    public async Task<ActionResult<AuthResponse>> Login(LoginRequest request, CancellationToken ct)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        var user = await db.Users
            .Include(u => u.Settings)
            .Include(u => u.Subscription)
            .FirstOrDefaultAsync(u => u.Email == email, ct);

        if (user is null || !BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
        {
            return Unauthorized(new { error = "Invalid email or password." });
        }

        var (rawRefresh, refreshEntity) = tokens.CreateRefreshToken(user.Id);
        db.RefreshTokens.Add(refreshEntity);
        await db.SaveChangesAsync(ct);

        return Ok(BuildResponse(user, rawRefresh));
    }

    [HttpPost("refresh")]
    public async Task<ActionResult<AuthResponse>> Refresh(RefreshRequest request, CancellationToken ct)
    {
        var hash = TokenService.HashToken(request.RefreshToken);
        var stored = await db.RefreshTokens
            .Include(t => t.User).ThenInclude(u => u.Settings)
            .Include(t => t.User).ThenInclude(u => u.Subscription)
            .FirstOrDefaultAsync(t => t.TokenHash == hash, ct);

        if (stored is null || !stored.IsActive)
        {
            return Unauthorized(new { error = "Refresh token is invalid or expired." });
        }

        stored.RevokedAt = DateTimeOffset.UtcNow;
        var (rawRefresh, refreshEntity) = tokens.CreateRefreshToken(stored.UserId);
        db.RefreshTokens.Add(refreshEntity);
        await db.SaveChangesAsync(ct);

        return Ok(BuildResponse(stored.User, rawRefresh));
    }

    private AuthResponse BuildResponse(User user, string rawRefreshToken) => new(
        tokens.CreateAccessToken(user),
        rawRefreshToken,
        new UserDto(
            user.Id,
            user.Email,
            user.Timezone,
            user.CreatedAt,
            user.Settings?.OnboardingCompleted ?? false,
            user.Subscription?.IsPremium ?? false));
}
