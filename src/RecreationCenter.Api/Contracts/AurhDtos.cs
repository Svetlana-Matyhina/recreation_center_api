using System.ComponentModel.DataAnnotations;

namespace RecreationCenter.Api.Contracts.Auth;

public record LoginRequest(
    [Required] string Login,
    [Required] string Password);

public record LoginResponse(
    string AccessToken,
    int UserId,
    string Role,
    string FullName);

public record ChangePasswordRequest(
    [Required] string CurrentPassword,
    [Required, StringLength(100, MinimumLength = 6)] string NewPassword);

public record ChangeRoleRequest(
    [Required] string Role);