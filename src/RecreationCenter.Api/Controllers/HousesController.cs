using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RecreationCenter.Api.Contracts;
using RecreationCenter.Api.Data;
using RecreationCenter.Api.Data.Entities;

namespace RecreationCenter.Api.Controllers;

[ApiController]
[Route("api/houses")]
public class HousesController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IEnumerable<HouseListItemDto>>> GetAll(
        [FromQuery] DateOnly? dateIn, [FromQuery] DateOnly? dateOut,
        [FromQuery] int? categoryId, [FromQuery] int? areaId, [FromQuery] int? minCapacity)
    {
        if (dateIn.HasValue && dateOut.HasValue && dateIn >= dateOut)
            return BadRequest("Дата заезда должна быть раньше даты выезда");

        var query = db.Houses.AsNoTracking().AsQueryable();

        if (categoryId.HasValue) query = query.Where(h => h.CategoryId == categoryId.Value);
        if (areaId.HasValue) query = query.Where(h => h.AreaId == areaId.Value);
        if (minCapacity.HasValue) query = query.Where(h => h.Capacity >= minCapacity.Value);

        if (dateIn.HasValue && dateOut.HasValue)
        {
            query = query.Where(h => !h.Bookings.Any(b =>
                b.Status != "Cancelled" && dateIn.Value < b.DateOut && dateOut.Value > b.DateIn));
        }

        var list = await query.Select(h => new HouseListItemDto(
            h.Id, h.Code, h.Capacity, h.HousePrice,
            h.CategoryId, h.Category!.CategoryName,
            h.AreaId, h.Area!.Name,
            h.HousePrice + h.Category.CategoryPrice + h.Area.AreaPrice
        )).ToListAsync();

        return Ok(list);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<HouseDetailDto>> GetById(int id)
    {
        var dto = await GetHouseDetailAsync(id);
        return dto is null ? NotFound() : Ok(dto);
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<HouseDetailDto>> Create([FromBody] CreateHouseRequest req)
    {
        var code = req.Code.Trim();
        if (await db.Houses.AnyAsync(h => h.Code == code)) return Conflict("Дом с таким кодом уже существует");
        if (!await db.Categories.AnyAsync(c => c.Id == req.CategoryId)) return NotFound("Категория не найдена");
        if (!await db.Areas.AnyAsync(a => a.Id == req.AreaId)) return NotFound("Зона не найдена");

        var house = new House
        {
            Code = code, Capacity = req.Capacity, HousePrice = req.HousePrice,
            CategoryId = req.CategoryId, AreaId = req.AreaId
        };
        db.Houses.Add(house);
        await db.SaveChangesAsync();

        var createdDto = await GetHouseDetailAsync(house.Id);
        return CreatedAtAction(nameof(GetById), new { id = house.Id }, createdDto);
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = "Admin,Manager")]
    public async Task<ActionResult<HouseDetailDto>> Update(int id, [FromBody] UpdateHouseRequest req)
    {
        var house = await db.Houses.FindAsync(id);
        if (house is null) return NotFound("Дом не найден");

        var code = req.Code.Trim();
        if (await db.Houses.AnyAsync(h => h.Code == code && h.Id != id))
            return Conflict("Дом с таким кодом уже существует");
        if (!await db.Categories.AnyAsync(c => c.Id == req.CategoryId))
            return NotFound("Категория не найдена");
        if (!await db.Areas.AnyAsync(a => a.Id == req.AreaId))
            return NotFound("Зона не найдена");

        house.Code = code;
        house.Capacity = req.Capacity;
        house.HousePrice = req.HousePrice;
        house.CategoryId = req.CategoryId;
        house.AreaId = req.AreaId;
        await db.SaveChangesAsync();

        var updatedDto = await GetHouseDetailAsync(id);
        return Ok(updatedDto);
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(int id)
    {
        var house = await db.Houses.FindAsync(id);
        if (house is null) return NotFound();
        if (await db.Bookings.AnyAsync(b => b.HouseId == id)) return Conflict("Нельзя удалить дом с бронированиями");

        db.Houses.Remove(house);
        await db.SaveChangesAsync();
        return NoContent();
    }

    private async Task<HouseDetailDto?> GetHouseDetailAsync(int id) =>
        await db.Houses.AsNoTracking()
            .Where(x => x.Id == id)
            .Select(h => new HouseDetailDto(
                h.Id, h.Code, h.Capacity, h.HousePrice,
                new CategoryDto(h.Category!.Id, h.Category.CategoryName, h.Category.CategoryPrice, h.Category.Description),
                new AreaDto(h.Area!.Id, h.Area.Name, h.Area.AreaPrice)))
            .FirstOrDefaultAsync();
}