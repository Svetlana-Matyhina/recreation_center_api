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
        [FromQuery] DateTime? dateIn, [FromQuery] DateTime? dateOut,
        [FromQuery] int? categoryId, [FromQuery] int? areaId, [FromQuery] int? minCapacity)
    {
        if (dateIn.HasValue && dateOut.HasValue && dateIn >= dateOut)
            return BadRequest("Дата заезда должна быть раньше даты выезда");

        var query = db.Houses.AsNoTracking()
            .Include(h => h.Category)
            .Include(h => h.Area)
            .AsQueryable();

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
        var h = await db.Houses.AsNoTracking()
            .Include(x => x.Category).Include(x => x.Area)
            .FirstOrDefaultAsync(x => x.Id == id);

        if (h is null) return NotFound();

        return Ok(new HouseDetailDto(
            h.Id, h.Code, h.Capacity, h.HousePrice,
            new CategoryDto(h.Category!.Id, h.Category.CategoryName, h.Category.CategoryPrice, h.Category.Description),
            new AreaDto(h.Area!.Id, h.Area.Name, h.Area.AreaPrice)));
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Create([FromBody] UpsertHouseRequest req)
    {
        if (await db.Houses.AnyAsync(h => h.Code == req.Code)) return Conflict("Дом с таким кодом уже существует");
        if (!await db.Categories.AnyAsync(c => c.Id == req.CategoryId)) return NotFound("Категория не найдена");
        if (!await db.Areas.AnyAsync(a => a.Id == req.AreaId)) return NotFound("Зона не найдена");

        var house = new House
        {
            Code = req.Code.Trim(), Capacity = req.Capacity, HousePrice = req.HousePrice,
            CategoryId = req.CategoryId, AreaId = req.AreaId
        };
        db.Houses.Add(house);
        await db.SaveChangesAsync();
        return CreatedAtAction(nameof(GetById), new { id = house.Id }, house);
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = "Admin,Manager")]
    public async Task<IActionResult> Update(int id, [FromBody] UpsertHouseRequest req)
    {
        var house = await db.Houses.FindAsync(id);
        if (house is null) return NotFound();

        house.Code = req.Code.Trim();
        house.Capacity = req.Capacity;
        house.HousePrice = req.HousePrice;
        house.CategoryId = req.CategoryId;
        house.AreaId = req.AreaId;
        await db.SaveChangesAsync();
        return Ok(house);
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
}