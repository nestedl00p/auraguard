using System.ComponentModel.DataAnnotations;

namespace AuraGuard.Api.Contracts;

public record RegisterRequest(
    [Required, EmailAddress, MaxLength(320)] string Email,
    [Required, MinLength(8), MaxLength(128)] string Password,
    string? Timezone);

public record LoginRequest(
    [Required, EmailAddress] string Email,
    [Required] string Password);

public record RefreshRequest([Required] string RefreshToken);

public record AuthResponse(string AccessToken, string RefreshToken, UserDto User);

public record UserDto(
    Guid Id,
    string Email,
    string Timezone,
    DateTimeOffset CreatedAt,
    bool OnboardingCompleted,
    bool IsPremium);
