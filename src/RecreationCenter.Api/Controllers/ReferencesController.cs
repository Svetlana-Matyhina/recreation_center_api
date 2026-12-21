using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RecreationCenter.Api.Contracts;
using RecreationCenter.Api.Data;
using RecreationCenter.Api.Data.Entities;

namespace RecreationCenter.Api.Controllers;

[ApiController]
[Route("api/categories")]
public class CategoriesController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IEnumerable<CategoryDto>>> GetAll() =>
        Ok(await db.Categories.AsNoTracking()
            .Select(c => new CategoryDto(c.Id, c.CategoryName, c.CategoryPrice, c.Description))
            .ToListAsync());

    [HttpGet("{id:int}")]
    public async Task<ActionResult<CategoryDto>> GetById(int id)
    {
        var c = await db.Categories.FindAsync(id);
        return c is null ? NotFound() : Ok(new CategoryDto(c.Id, c.CategoryName, c.CategoryPrice, c.Description));
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<CategoryDto>> Create([FromBody] CreateCategoryRequest req)
    {
        var name = req.CategoryName.Trim();
        if (await db.Categories.AnyAsync(c => c.CategoryName == name))
            return Conflict("Категория с таким названием уже существует");

        var entity = new Category { CategoryName = name, CategoryPrice = req.CategoryPrice, Description = req.Description };
        db.Categories.Add(entity);
        await db.SaveChangesAsync();
        return CreatedAtAction(nameof(GetById), new { id = entity.Id }, new CategoryDto(entity.Id, entity.CategoryName, entity.CategoryPrice, entity.Description));
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<CategoryDto>> Update(int id, [FromBody] UpdateCategoryRequest req)
    {
        var entity = await db.Categories.FindAsync(id);
        if (entity is null) return NotFound();

        var name = req.CategoryName.Trim();
        if (await db.Categories.AnyAsync(c => c.CategoryName == name && c.Id != id))
            return Conflict("Категория с таким названием уже существует");

        entity.CategoryName = name;
        entity.CategoryPrice = req.CategoryPrice;
        entity.Description = req.Description;
        await db.SaveChangesAsync();
        return Ok(new CategoryDto(entity.Id, entity.CategoryName, entity.CategoryPrice, entity.Description));
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(int id)
    {
        var entity = await db.Categories.FindAsync(id);
        if (entity is null) return NotFound();
        if (await db.Houses.AnyAsync(h => h.CategoryId == id)) return Conflict("Категория привязана к домам");

        db.Categories.Remove(entity);
        await db.SaveChangesAsync();
        return NoContent();
    }
}

[ApiController]
[Route("api/areas")]
public class AreasController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IEnumerable<AreaDto>>> GetAll() =>
        Ok(await db.Areas.AsNoTracking().Select(a => new AreaDto(a.Id, a.Name, a.AreaPrice)).ToListAsync());

    [HttpGet("{id:int}")]
    public async Task<ActionResult<AreaDto>> GetById(int id)
    {
        var a = await db.Areas.FindAsync(id);
        return a is null ? NotFound() : Ok(new AreaDto(a.Id, a.Name, a.AreaPrice));
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<AreaDto>> Create([FromBody] CreateAreaRequest req)
    {
        var name = req.Name.Trim();
        if (await db.Areas.AnyAsync(a => a.Name == name)) return Conflict("Зона уже существует");

        var entity = new Area { Name = name, AreaPrice = req.AreaPrice };
        db.Areas.Add(entity);
        await db.SaveChangesAsync();
        return CreatedAtAction(nameof(GetById), new { id = entity.Id }, new AreaDto(entity.Id, entity.Name, entity.AreaPrice));
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<AreaDto>> Update(int id, [FromBody] UpdateAreaRequest req)
    {
        var entity = await db.Areas.FindAsync(id);
        if (entity is null) return NotFound();

        var name = req.Name.Trim();
        if (await db.Areas.AnyAsync(a => a.Name == name && a.Id != id))
            return Conflict("Зона с таким названием уже существует");

        entity.Name = name;
        entity.AreaPrice = req.AreaPrice;
        await db.SaveChangesAsync();
        return Ok(new AreaDto(entity.Id, entity.Name, entity.AreaPrice));
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(int id)
    {
        var entity = await db.Areas.FindAsync(id);
        if (entity is null) return NotFound();
        if (await db.Houses.AnyAsync(h => h.AreaId == id)) return Conflict("Зона привязана к домам");

        db.Areas.Remove(entity);
        await db.SaveChangesAsync();
        return NoContent();
    }
}

[ApiController]
[Route("api/additional-options")]
public class AdditionalOptionsController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IEnumerable<AdditionalOptionDto>>> GetAll() =>
        Ok(await db.AdditionalOptions.AsNoTracking().Select(o => new AdditionalOptionDto(o.Id, o.OptionName, o.OptionPrice)).ToListAsync());

    [HttpGet("{id:int}")]
    public async Task<ActionResult<AdditionalOptionDto>> GetById(int id)
    {
        var o = await db.AdditionalOptions.FindAsync(id);
        return o is null ? NotFound() : Ok(new AdditionalOptionDto(o.Id, o.OptionName, o.OptionPrice));
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<AdditionalOptionDto>> Create([FromBody] CreateAdditionalOptionRequest req)
    {
        var name = req.OptionName.Trim();
        if (await db.AdditionalOptions.AnyAsync(o => o.OptionName == name)) return Conflict("Опция уже существует");

        var entity = new AdditionalOption { OptionName = name, OptionPrice = req.OptionPrice };
        db.AdditionalOptions.Add(entity);
        await db.SaveChangesAsync();
        return CreatedAtAction(nameof(GetById), new { id = entity.Id }, new AdditionalOptionDto(entity.Id, entity.OptionName, entity.OptionPrice));
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<AdditionalOptionDto>> Update(int id, [FromBody] UpdateAdditionalOptionRequest req)
    {
        var entity = await db.AdditionalOptions.FindAsync(id);
        if (entity is null) return NotFound();

        var name = req.OptionName.Trim();
        if (await db.AdditionalOptions.AnyAsync(o => o.OptionName == name && o.Id != id))
            return Conflict("Опция с таким названием уже существует");

        entity.OptionName = name;
        entity.OptionPrice = req.OptionPrice;
        await db.SaveChangesAsync();
        return Ok(new AdditionalOptionDto(entity.Id, entity.OptionName, entity.OptionPrice));
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(int id)
    {
        var entity = await db.AdditionalOptions.FindAsync(id);
        if (entity is null) return NotFound();
        if (await db.BookingAdditionalOptions.AnyAsync(x => x.AdditionalOptionId == id)) return Conflict("Опция используется в бронях");

        db.AdditionalOptions.Remove(entity);
        await db.SaveChangesAsync();
        return NoContent();
    }
}

[ApiController]
[Route("api/audit-logs")]
[Authorize(Roles = "Admin")]
public class AuditLogsController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] string? tableName, [FromQuery] string? actionType)
    {
        var query = db.AuditLogs.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(tableName)) query = query.Where(l => l.TableName == tableName);
        if (!string.IsNullOrWhiteSpace(actionType)) query = query.Where(l => l.ActionType == actionType);

        var items = await query.OrderByDescending(l => l.ActionTime).Take(100).ToListAsync();
        return Ok(items);
    }
}