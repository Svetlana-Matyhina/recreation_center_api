using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RecreationCenter.Api.Contracts;
using RecreationCenter.Api.Data;
using RecreationCenter.Api.Data.Entities;

namespace RecreationCenter.Api.Controllers;

[ApiController]
[Route("api/users")]
public class UsersController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IEnumerable<UserDto>>> GetAll([FromQuery] string? role)
    {
        var q = db.Users.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(role)) q = q.Where(u => u.Role == role);
        return Ok(await q.Select(u => new UserDto(u.Id, u.FullName, u.Birthday, u.Role, u.Login)).ToListAsync());
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<UserDto>> GetById(int id)
    {
        var u = await db.Users.FindAsync(id);
        return u is null ? NotFound() : Ok(new UserDto(u.Id, u.FullName, u.Birthday, u.Role, u.Login));
    }

    [HttpPost]
    public async Task<ActionResult<UserDto>> Create([FromBody] CreateUserRequest req)
    {
        if (await db.Users.AnyAsync(u => u.Login == req.Login)) return Conflict("Логин уже занят");

        var user = new User
        {
            FullName = req.FullName.Trim(),
            Birthday = req.Birthday,
            Login = req.Login.Trim(),
            PasswordHash = req.Password, // В День 4 заменим на хэширование BCrypt
            Role = "Client"
        };
        db.Users.Add(user);
        await db.SaveChangesAsync();

        var dto = new UserDto(user.Id, user.FullName, user.Birthday, user.Role, user.Login);
        return CreatedAtAction(nameof(GetById), new { id = user.Id }, dto);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<UserDto>> Update(int id, [FromBody] UpdateUserRequest req)
    {
        var user = await db.Users.FindAsync(id);
        if (user is null) return NotFound();

        user.FullName = req.FullName.Trim();
        user.Birthday = req.Birthday;
        user.Login = req.Login.Trim();
        await db.SaveChangesAsync();
        return Ok(new UserDto(user.Id, user.FullName, user.Birthday, user.Role, user.Login));
    }

    [HttpDelete("{id:int}")]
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