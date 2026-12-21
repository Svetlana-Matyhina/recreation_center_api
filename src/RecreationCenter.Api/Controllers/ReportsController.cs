using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RecreationCenter.Api.Contracts;
using RecreationCenter.Api.Data;

namespace RecreationCenter.Api.Controllers;

[ApiController]
[Route("api/reports")]
[Authorize(Roles = "Admin,Manager")]
public class ReportsController(AppDbContext db) : ControllerBase
{
    [HttpGet("bookings-summary")]
    public async Task<ActionResult<IEnumerable<BookingsSummaryReportItem>>> GetBookingsSummary(
        [FromQuery] DateOnly from, [FromQuery] DateOnly to)
    {
        if (from > to) return BadRequest("Дата начала периода не может быть больше даты окончания");

        var data = await db.Bookings.AsNoTracking()
            .Include(b => b.House).ThenInclude(h => h!.Category)
            .Where(b => b.Status != "Cancelled" && b.DateIn >= from && b.DateIn <= to)
            .ToListAsync();

        var result = data
            .GroupBy(b => new { b.House!.CategoryId, b.House.Category!.CategoryName })
            .Select(g => new BookingsSummaryReportItem(
                g.Key.CategoryId,
                g.Key.CategoryName,
                g.Count(),
                g.Sum(x => x.Deposit),
                Math.Round(g.Average(x => Math.Max(1, x.DateOut.DayNumber - x.DateIn.DayNumber)), 1)
            )).ToList();

        return Ok(result);
    }

    [HttpGet("popular-houses")]
    public async Task<ActionResult<IEnumerable<PopularHouseReportItem>>> GetPopularHouses(
        [FromQuery] DateOnly from, [FromQuery] DateOnly to, [FromQuery] int limit = 10)
    {
        if (from > to) return BadRequest("Дата начала периода не может быть больше даты окончания");
        if (limit is < 1 or > 50) return BadRequest("Параметр limit должен быть от 1 до 50");

        var data = await db.Bookings.AsNoTracking()
            .Include(b => b.House).ThenInclude(h => h!.Category)
            .Where(b => b.Status != "Cancelled" && b.DateIn >= from && b.DateIn <= to)
            .ToListAsync();

        var result = data
            .GroupBy(b => new { b.HouseId, b.House!.Code, b.House.Category!.CategoryName })
            .Select(g => new PopularHouseReportItem(
                g.Key.HouseId,
                g.Key.Code,
                g.Key.CategoryName,
                g.Count(),
                g.Max(x => Math.Max(1, x.DateOut.DayNumber - x.DateIn.DayNumber)),
                Math.Round(g.Average(x => Math.Max(1, x.DateOut.DayNumber - x.DateIn.DayNumber)), 1)
            ))
            .OrderByDescending(x => x.BookingsCount)
            .Take(limit)
            .ToList();

        return Ok(result);
    }

    [HttpGet("additional-options-stats")]
    public async Task<ActionResult<IEnumerable<AdditionalOptionReportItem>>> GetAdditionalOptionsStats(
        [FromQuery] DateOnly from, [FromQuery] DateOnly to)
    {
        if (from > to) return BadRequest("Дата начала периода не может быть больше даты окончания");

        var data = await db.BookingAdditionalOptions.AsNoTracking()
            .Include(x => x.AdditionalOption)
            .Include(x => x.Booking)
            .Where(x => x.Booking!.Status != "Cancelled" && x.Booking.DateIn >= from && x.Booking.DateIn <= to)
            .ToListAsync();

        var result = data
            .GroupBy(x => new { x.AdditionalOptionId, x.AdditionalOption!.OptionName })
            .Select(g => new AdditionalOptionReportItem(
                g.Key.AdditionalOptionId,
                g.Key.OptionName,
                g.Count(),
                g.Sum(x => x.AdditionalOption!.OptionPrice)
            ))
            .OrderByDescending(x => x.TimesOrdered)
            .ToList();

        return Ok(result);
    }
}