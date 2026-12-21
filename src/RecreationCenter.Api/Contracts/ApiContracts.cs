using System.ComponentModel.DataAnnotations;

namespace RecreationCenter.Api.Contracts;

// --- Справочники ---
public record CategoryDto(int Id, string CategoryName, decimal CategoryPrice, string? Description);
public record CreateCategoryRequest(
    [Required, StringLength(45, MinimumLength = 2)] string CategoryName,
    [Range(0, 1000000)] decimal CategoryPrice,
    [StringLength(255)] string? Description);
public record UpdateCategoryRequest(
    [Required, StringLength(45, MinimumLength = 2)] string CategoryName,
    [Range(0, 1000000)] decimal CategoryPrice,
    [StringLength(255)] string? Description);

public record AreaDto(int Id, string Name, decimal AreaPrice);
public record CreateAreaRequest(
    [Required, StringLength(45, MinimumLength = 2)] string Name,
    [Range(0, 1000000)] decimal AreaPrice);
public record UpdateAreaRequest(
    [Required, StringLength(45, MinimumLength = 2)] string Name,
    [Range(0, 1000000)] decimal AreaPrice);

public record AdditionalOptionDto(int Id, string OptionName, decimal OptionPrice);
public record CreateAdditionalOptionRequest(
    [Required, StringLength(45, MinimumLength = 2)] string OptionName,
    [Range(0, 1000000)] decimal OptionPrice);
public record UpdateAdditionalOptionRequest(
    [Required, StringLength(45, MinimumLength = 2)] string OptionName,
    [Range(0, 1000000)] decimal OptionPrice);

// --- Дома ---
public record HouseListItemDto(
    int Id, string Code, int Capacity, decimal HousePrice,
    int CategoryId, string CategoryName, int AreaId, string AreaName, decimal TotalDailyPrice);

public record HouseDetailDto(int Id, string Code, int Capacity, decimal HousePrice, CategoryDto Category, AreaDto Area);

public record CreateHouseRequest(
    [Required, StringLength(45, MinimumLength = 1)] string Code,
    [Range(1, 20)] int Capacity,
    [Range(0, 10000000)] decimal HousePrice,
    [Range(1, int.MaxValue)] int CategoryId,
    [Range(1, int.MaxValue)] int AreaId);

public record UpdateHouseRequest(
    [Required, StringLength(45, MinimumLength = 1)] string Code,
    [Range(1, 20)] int Capacity,
    [Range(0, 10000000)] decimal HousePrice,
    [Range(1, int.MaxValue)] int CategoryId,
    [Range(1, int.MaxValue)] int AreaId);

// --- Пользователи ---
public record UserDto(int Id, string FullName, DateOnly Birthday, string Role, string Login);

public record CreateUserRequest(
    [Required, StringLength(100, MinimumLength = 2)] string FullName,
    [Required] DateOnly Birthday,
    [Required, StringLength(45, MinimumLength = 3)] string Login,
    [Required, StringLength(100, MinimumLength = 6)] string Password);

public record UpdateUserRequest(
    [Required, StringLength(100, MinimumLength = 2)] string FullName,
    [Required] DateOnly Birthday,
    [Required, StringLength(45, MinimumLength = 3)] string Login);

// --- Бронирования (со вложенными объектами по спецификации) ---
public record BookingHouseShortDto(int Id, string Code);
public record BookingUserShortDto(int Id, string FullName);

public record BookingDetailDto(
    int Id, string Status, DateOnly DateIn, DateOnly DateOut,
    decimal Deposit, bool DepositRefund, string? RefundComment, DateTime CreatedAt,
    BookingHouseShortDto House, BookingUserShortDto Client,
    BookingUserShortDto? Employee, List<AdditionalOptionDto> AdditionalOptions);

public record CreateBookingRequest(
    [Range(1, int.MaxValue)] int HouseId,
    [Required] DateOnly DateIn,
    [Required] DateOnly DateOut,
    int? ClientId,
    List<int>? AdditionalOptionIds);

public record DepositRefundRequest(bool DepositRefund, [StringLength(255)] string? RefundComment);

// --- Отчёты ---
public record BookingsSummaryReportItem(int CategoryId, string CategoryName, int BookingsCount, decimal TotalDeposits, double AvgStayDays);
public record PopularHouseReportItem(int HouseId, string Code, string CategoryName, int BookingsCount, int MaxStayDays, double AvgStayDays);
public record AdditionalOptionReportItem(int AdditionalOptionId, string OptionName, int TimesOrdered, decimal TotalRevenue);