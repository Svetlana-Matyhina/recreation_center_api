using System.ComponentModel.DataAnnotations;

namespace RecreationCenter.Api.Contracts;

// --- Справочники ---
public record CategoryDto(int Id, string CategoryName, decimal CategoryPrice, string? Description);
public record UpsertCategoryRequest(
    [Required, StringLength(45, MinimumLength = 2)] string CategoryName,
    [Range(0, 1000000)] decimal CategoryPrice,
    [StringLength(255)] string? Description);

public record AreaDto(int Id, string Name, decimal AreaPrice);
public record UpsertAreaRequest(
    [Required, StringLength(45, MinimumLength = 2)] string Name,
    [Range(0, 1000000)] decimal AreaPrice);

public record AdditionalOptionDto(int Id, string OptionName, decimal OptionPrice);
public record UpsertAdditionalOptionRequest(
    [Required, StringLength(45, MinimumLength = 2)] string OptionName,
    [Range(0, 1000000)] decimal OptionPrice);

// --- Дома ---
public record HouseListItemDto(
    int Id, string Code, int Capacity, decimal HousePrice,
    int CategoryId, string CategoryName, int AreaId, string AreaName, decimal TotalDailyPrice);

public record HouseDetailDto(int Id, string Code, int Capacity, decimal HousePrice, CategoryDto Category, AreaDto Area);

public record UpsertHouseRequest(
    [Required, StringLength(45, MinimumLength = 1)] string Code,
    [Range(1, 20)] int Capacity,
    [Range(0, 10000000)] decimal HousePrice,
    [Range(1, int.MaxValue)] int CategoryId,
    [Range(1, int.MaxValue)] int AreaId);

// --- Пользователи ---
public record UserDto(int Id, string FullName, DateTime Birthday, string Role, string Login);
public record CreateUserRequest(
    [Required, StringLength(100, MinimumLength = 2)] string FullName,
    DateTime Birthday,
    [Required, StringLength(45, MinimumLength = 3)] string Login,
    [Required, StringLength(100, MinimumLength = 6)] string Password);

public record UpdateUserRequest(
    [Required, StringLength(100, MinimumLength = 2)] string FullName,
    DateTime Birthday,
    [Required, StringLength(45, MinimumLength = 3)] string Login);

// --- Бронирования ---
public record BookingDetailDto(
    int Id, string Status, DateTime DateIn, DateTime DateOut,
    decimal Deposit, int DepositRefund, string? RefundComment, DateTime CreatedAt,
    int HouseId, string HouseCode, int ClientId, string ClientName,
    int? EmployeeId, string? EmployeeName, List<AdditionalOptionDto> AdditionalOptions);

public record CreateBookingRequest(
    [Range(1, int.MaxValue)] int HouseId,
    DateTime DateIn,
    DateTime DateOut,
    [Range(1, int.MaxValue)] int ClientId,
    List<int>? AdditionalOptionIds);

public record ConfirmBookingRequest(int EmployeeId);
public record DepositRefundRequest([Range(0, 1)] int DepositRefund, [StringLength(255)] string? RefundComment);

// --- Отчёты ---
public record BookingsSummaryReportItem(int CategoryId, string CategoryName, int BookingsCount, decimal TotalDeposits, double AvgStayDays);
public record PopularHouseReportItem(int HouseId, string Code, string CategoryName, int BookingsCount, int MaxStayDays, double AvgStayDays);
public record AdditionalOptionReportItem(int AdditionalOptionId, string OptionName, int TimesOrdered, decimal TotalRevenue);