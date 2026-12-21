using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RecreationCenter.Api.Contracts;
using RecreationCenter.Api.Contracts.Auth;
using RecreationCenter.Api.Data;
using RecreationCenter.Api.Data.Entities;

namespace RecreationCenter.Api.Controllers;

[ApiController]
[Route("api/users")]
public class UsersController(AppDbContext db, IPasswordHasher<User> hasher) : ControllerBase
{
    private int CurrentUserId => int.Parse(User.FindFirstValue("userId") ?? User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    private string CurrentUserRole => User.FindFirstValue("role") ?? User.FindFirstValue(ClaimTypes.Role) ?? "";

    [HttpGet]
    [Authorize(Roles = "Admin,Manager")]
    public async Task<ActionResult<IEnumerable<UserDto>>> GetAll([FromQuery] string? role)
    {
        var q = db.Users.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(role)) q = q.Where(u => u.Role == role);
        return Ok(await q.Select(u => new UserDto(u.Id, u.FullName, u.Birthday, u.Role, u.Login)).ToListAsync());
    }

    [HttpGet("{id:int}")]
    [Authorize]
    public async Task<ActionResult<UserDto>> GetById(int id)
    {
        if (CurrentUserRole == "Client" && CurrentUserId != id)
            return Forbid();

        var u = await db.Users.FindAsync(id);
        return u is null ? NotFound() : Ok(new UserDto(u.Id, u.FullName, u.Birthday, u.Role, u.Login));
    }

    [HttpPost]
    [AllowAnonymous]
    public async Task<ActionResult<UserDto>> Create([FromBody] CreateUserRequest req)
    {
        var login = req.Login.Trim();
        if (await db.Users.AnyAsync(u => u.Login == login)) return Conflict("Логин уже занят");

        var user = new User
        {
            FullName = req.FullName.Trim(),
            Birthday = req.Birthday,
            Login = login,
            Role = "Client",
            IsActive = true
        };
        user.Password = hasher.HashPassword(user, req.Password);

        db.Users.Add(user);
        await db.SaveChangesAsync();

        var dto = new UserDto(user.Id, user.FullName, user.Birthday, user.Role, user.Login);
        return CreatedAtAction(nameof(GetById), new { id = user.Id }, dto);
    }

    [HttpPut("{id:int}")]
    [Authorize]
    public async Task<ActionResult<UserDto>> Update(int id, [FromBody] UpdateUserRequest req)
    {
        if (CurrentUserRole != "Admin" && CurrentUserId != id)
            return Forbid();

        var user = await db.Users.FindAsync(id);
        if (user is null) return NotFound();

        var login = req.Login.Trim();
        if (await db.Users.AnyAsync(u => u.Login == login && u.Id != id))
            return Conflict("Логин уже занят");

        user.FullName = req.FullName.Trim();
        user.Birthday = req.Birthday;
        user.Login = login;
        await db.SaveChangesAsync();
        return Ok(new UserDto(user.Id, user.FullName, user.Birthday, user.Role, user.Login));
    }

    [HttpPatch("{id:int}/role")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> ChangeRole(int id, [FromBody] ChangeRoleRequest req)
    {
        if (req.Role is not ("Client" or "Manager" or "Admin"))
            return BadRequest("Допустимые роли: Client, Manager, Admin");

        var user = await db.Users.FindAsync(id);
        if (user is null) return NotFound();

        user.Role = req.Role;
        await db.SaveChangesAsync();
        return Ok(new { user.Id, user.FullName, user.Role });
    }

    [HttpPost("{id:int}/change-password")]
    [Authorize]
    public async Task<IActionResult> ChangePassword(int id, [FromBody] ChangePasswordRequest req)
    {
        if (CurrentUserRole != "Admin" && CurrentUserId != id)
            return Forbid();

        var user = await db.Users.FindAsync(id);
        if (user is null) return NotFound();

        if (CurrentUserRole != "Admin")
        {
            var verify = hasher.VerifyHashedPassword(user, user.Password, req.CurrentPassword);
            if (verify == PasswordVerificationResult.Failed)
                return BadRequest("Неверный текущий пароль");
        }

        user.Password = hasher.HashPassword(user, req.NewPassword);
        await db.SaveChangesAsync();
        return Ok(new { message = "Пароль успешно изменён" });
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(int id)
    {
        var user = await db.Users.FindAsync(id);
        if (user is null) return NotFound();
        if (await db.Bookings.AnyAsync(b => b.ClientId == id || b.EmployeeId == id))
            return Conflict("Пользователь связан с бронированиями");

        db.Users.Remove(user);
        await db.SaveChangesAsync();
        return NoContent();
    }
}