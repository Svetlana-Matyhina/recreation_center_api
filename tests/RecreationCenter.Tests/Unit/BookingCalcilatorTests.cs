using RecreationCenter.Api.Services;
using Xunit;

namespace RecreationCenter.Tests.Unit;

public class BookingCalculatorTests
{
    [Theory]
    [InlineData(5000, 1000, 500, 6500)] // T-01: стандартный расчёт
    [InlineData(4000, 0, 0, 4000)]      // T-02: нулевые надбавки (граница)
    public void CalculateDailyTotal_ValidPrices_ReturnsExpectedSum(
        decimal house, decimal category, decimal area, decimal expected)
    {
        // Act
        var actual = BookingCalculator.CalculateDailyTotal(house, category, area);

        // Assert
        Assert.Equal(expected, actual);
    }

    [Fact]
    public void CalculateDailyTotal_NegativePrice_ThrowsArgumentException() // T-03
    {
        // Arrange & Act & Assert
        Assert.Throws<ArgumentException>(() =>
            BookingCalculator.CalculateDailyTotal(-100m, 1000m, 500m));
    }

    [Fact]
    public void CalculateStayDays_OneDayDifference_ReturnsOne() // T-04: граница 1 сутки
    {
        // Arrange
        var dateIn = new DateOnly(2026, 8, 1);
        var dateOut = new DateOnly(2026, 8, 2);

        // Act
        var days = BookingCalculator.CalculateStayDays(dateIn, dateOut);

        // Assert
        Assert.Equal(1, days);
    }

    [Theory]
    [InlineData("2026-08-01", "2026-08-01")] // T-05: граница 0 дней
    [InlineData("2026-08-05", "2026-08-01")] // дата выезда раньше заезда
    public void CalculateStayDays_InvalidDates_ThrowsArgumentException(string inStr, string outStr)
    {
        var dateIn = DateOnly.Parse(inStr);
        var dateOut = DateOnly.Parse(outStr);

        Assert.Throws<ArgumentException>(() =>
            BookingCalculator.CalculateStayDays(dateIn, dateOut));
    }

    [Fact]
    public void CalculateDeposit_FourDays_ReturnsThirtyPercent() // T-06
    {
        // Arrange
        decimal dailyTotal = 6500m;
        int days = 4;

        // Act
        var deposit = BookingCalculator.CalculateDeposit(dailyTotal, days);

        // Assert
        Assert.Equal(7800m, deposit);
    }

    [Theory]
    [InlineData("Pending", true)]   // T-07
    [InlineData("Confirmed", false)]
    [InlineData("Cancelled", false)]
    public void CanConfirmBooking_ChecksStatusCorrectly(string status, bool expected)
    {
        var result = BookingCalculator.CanConfirmBooking(status);
        Assert.Equal(expected, result);
    }

    [Theory]
    [InlineData("Confirmed", true)] // T-08
    [InlineData("Pending", false)]
    [InlineData("Completed", false)]
    public void CanRefundDeposit_ChecksStatusCorrectly(string status, bool expected)
    {
        var result = BookingCalculator.CanRefundDeposit(status);
        Assert.Equal(expected, result);
    }
}