using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RecreationCenter.Api.Contracts;
using RecreationCenter.Api.Data;
using RecreationCenter.Api.Data.Entities;

namespace RecreationCenter.Api.Controllers;

[ApiController]
[Route("api/bookings")]
[Authorize]
public class BookingsController(AppDbContext db) : ControllerBase
{
    private int CurrentUserId => int.Parse(User.FindFirstValue("userId") ?? User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    private string CurrentUserRole => User.FindFirstValue("role") ?? User.FindFirstValue(ClaimTypes.Role) ?? "";

    [HttpGet]
    public async Task<ActionResult<IEnumerable<BookingDetailDto>>> GetAll([FromQuery] string? status, [FromQuery] int? houseId)
    {
        var query = db.Bookings.AsNoTracking()
            .Include(b => b.House).Include(b => b.Client).Include(b => b.Employee)
            .Include(b => b.BookingOptions).ThenInclude(bo => bo.AdditionalOption)
            .AsQueryable();

        if (CurrentUserRole == "Client")
            query = query.Where(b => b.ClientId == CurrentUserId);

        if (!string.IsNullOrWhiteSpace(status)) query = query.Where(b => b.Status == status);
        if (houseId.HasValue) query = query.Where(b => b.HouseId == houseId.Value);

        var items = await query.OrderByDescending(b => b.Id).ToListAsync();
        return Ok(items.Select(MapToDto));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<BookingDetailDto>> GetById(int id)
    {
        var b = await db.Bookings.AsNoTracking()
            .Include(x => x.House).Include(x => x.Client).Include(x => x.Employee)
            .Include(x => x.BookingOptions).ThenInclude(bo => bo.AdditionalOption)
            .FirstOrDefaultAsync(x => x.Id == id);

        if (b is null) return NotFound();
        if (CurrentUserRole == "Client" && b.ClientId != CurrentUserId) return Forbid();

        return Ok(MapToDto(b));
    }

     [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateBookingRequest req)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        if (req.DateIn < today) return BadRequest("Дата заезда не может быть в прошлом");
        if (req.DateIn >= req.DateOut) return BadRequest("Дата выезда должна быть позже даты заезда");

        var targetClientId = CurrentUserRole == "Client"
            ? CurrentUserId
            : (req.ClientId ?? 0);

        if (targetClientId <= 0 || !await db.Users.AnyAsync(u => u.Id == targetClientId))
            return NotFound("Клиент не найден");

        var house = await db.Houses.Include(h => h.Category).Include(h => h.Area)
            .FirstOrDefaultAsync(h => h.Id == req.HouseId);
        if (house is null) return NotFound("Дом не найден");

        await using var transaction = db.Database.IsRelational()
            ? await db.Database.BeginTransactionAsync()
            : null;

        var isOccupied = await db.Bookings.AnyAsync(b =>
            b.HouseId == req.HouseId && b.Status != "Cancelled" &&
            req.DateIn < b.DateOut && req.DateOut > b.DateIn);
        if (isOccupied) return Conflict("Дом уже забронирован на выбранные даты");

        var days = Math.Max(1, req.DateOut.DayNumber - req.DateIn.DayNumber);
        var dailyTotal = house.HousePrice + house.Category!.CategoryPrice + house.Area!.AreaPrice;
        var calculatedDeposit = Math.Round(dailyTotal * days * 0.3m, 2);

        var booking = new Booking
        {
            HouseId = req.HouseId,
            ClientId = targetClientId,
            DateIn = req.DateIn,
            DateOut = req.DateOut,
            Deposit = calculatedDeposit,
            DepositRefund = false,
            Status = "Pending",
            CreatedAt = DateTime.Now
        };

        if (req.AdditionalOptionIds is { Count: > 0 })
        {
            foreach (var optId in req.AdditionalOptionIds.Distinct())
            {
                if (!await db.AdditionalOptions.AnyAsync(o => o.Id == optId))
                    return NotFound($"Доп. опция с ID {optId} не найдена");
                booking.BookingOptions.Add(new BookingAdditionalOption { AdditionalOptionId = optId });
            }
        }

        db.Bookings.Add(booking);
        await db.SaveChangesAsync();

        if (transaction is not null)
            await transaction.CommitAsync();

        return CreatedAtAction(nameof(GetById), new { id = booking.Id }, new { booking.Id, booking.Status, booking.Deposit });
    }
    
    [HttpPost("{id:int}/confirm")]
    [Authorize(Roles = "Admin,Manager")]
    public async Task<IActionResult> Confirm(int id)
    {
        var booking = await db.Bookings.FindAsync(id);
        if (booking is null) return NotFound();
        if (booking.Status != "Pending") return Conflict("Подтвердить можно только бронь в статусе Pending");

        booking.Status = "Confirmed";
        booking.EmployeeId = CurrentUserId;
        await db.SaveChangesAsync();
        return Ok(new { booking.Id, booking.Status, booking.EmployeeId });
    }

    [HttpPost("{id:int}/cancel")]
    public async Task<IActionResult> Cancel(int id)
    {
        var booking = await db.Bookings.FindAsync(id);
        if (booking is null) return NotFound();
        if (CurrentUserRole == "Client" && booking.ClientId != CurrentUserId) return Forbid();
        if (booking.Status is "Cancelled" or "Completed") return Conflict("Бронь уже отменена или завершена");

        booking.Status = "Cancelled";
        await db.SaveChangesAsync();
        return Ok(new { booking.Id, booking.Status });
    }

    [HttpPost("{id:int}/deposit-refund")]
    [Authorize(Roles = "Admin,Manager")]
    public async Task<IActionResult> DepositRefund(int id, [FromBody] DepositRefundRequest req)
    {
        var booking = await db.Bookings.FindAsync(id);
        if (booking is null) return NotFound();
        if (booking.Status != "Confirmed")
            return Conflict("Осмотр и возврат залога возможны только для подтверждённой брони (Confirmed)");

        booking.DepositRefund = req.DepositRefund;
        booking.RefundComment = req.RefundComment;
        booking.Status = "Completed";
        await db.SaveChangesAsync();
        return Ok(new { booking.Id, booking.Status, booking.Deposit, booking.DepositRefund, booking.RefundComment });
    }

    private static BookingDetailDto MapToDto(Booking b) => new(
        b.Id, b.Status, b.DateIn, b.DateOut, b.Deposit, b.DepositRefund, b.RefundComment, b.CreatedAt,
        new BookingHouseShortDto(b.HouseId, b.House?.Code ?? ""),
        new BookingUserShortDto(b.ClientId, b.Client?.FullName ?? ""),
        b.EmployeeId.HasValue ? new BookingUserShortDto(b.EmployeeId.Value, b.Employee?.FullName ?? "") : null,
        b.BookingOptions.Where(bo => bo.AdditionalOption != null)
            .Select(bo => new AdditionalOptionDto(bo.AdditionalOption!.Id, bo.AdditionalOption.OptionName, bo.AdditionalOption.OptionPrice))
            .ToList()
    );
}