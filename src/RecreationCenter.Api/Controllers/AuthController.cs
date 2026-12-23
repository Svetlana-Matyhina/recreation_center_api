using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RecreationCenter.Api.Contracts.Auth;
using RecreationCenter.Api.Data;
using RecreationCenter.Api.Data.Entities;
using RecreationCenter.Api.Services;

namespace RecreationCenter.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController(AppDbContext db, JwtTokenService jwtService, IPasswordHasher<User> hasher) : ControllerBase
{
    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<ActionResult<LoginResponse>> Login([FromBody] LoginRequest req)
    {
        var user = await db.Users.FirstOrDefaultAsync(u => u.Login == req.Login);
        if (user is null || !user.IsActive)
            return Unauthorized("Неверный логин или учётная запись заблокирована");

        bool isPasswordValid;
        if (user.Password.StartsWith("AQAAAA"))
        {
            var result = hasher.VerifyHashedPassword(user, user.Password, req.Password);
            isPasswordValid = result != PasswordVerificationResult.Failed;
        }
        else
        {
            isPasswordValid = user.Password == req.Password;
            if (isPasswordValid)
            {
                user.Password = hasher.HashPassword(user, req.Password);
                await db.SaveChangesAsync();
            }
        }

        if (!isPasswordValid)
            return Unauthorized("Неверный логин или пароль");

        var token = jwtService.GenerateToken(user);
        return Ok(new LoginResponse(token, user.Id, user.Role, user.FullName));
    }

    [HttpGet("me")]
    [Authorize]
    public async Task<IActionResult> Me()
    {
        var idStr = User.FindFirstValue("userId") ?? User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!int.TryParse(idStr, out var userId))
            return Unauthorized();

        var user = await db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId);
        if (user is null) return NotFound();

        return Ok(new
        {
            user.Id,
            user.FullName,
            user.Birthday,
            user.Role,
            user.Login,
            user.IsActive
        });
    }
}