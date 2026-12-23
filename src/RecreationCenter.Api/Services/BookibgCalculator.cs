namespace RecreationCenter.Api.Services;

public static class BookingCalculator
{
    public static decimal CalculateDailyTotal(decimal housePrice, decimal categoryPrice, decimal areaPrice)
    {
        if (housePrice < 0 || categoryPrice < 0 || areaPrice < 0)
            throw new ArgumentException("Стоимость не может быть отрицательной");

        return housePrice + categoryPrice + areaPrice;
    }

    public static int CalculateStayDays(DateOnly dateIn, DateOnly dateOut)
    {
        if (dateOut <= dateIn)
            throw new ArgumentException("Дата выезда должна быть позже даты заезда");

        return dateOut.DayNumber - dateIn.DayNumber;
    }

    public static decimal CalculateDeposit(decimal dailyTotal, int days)
    {
        if (dailyTotal < 0) throw new ArgumentException("Тариф не может быть отрицательным");
        if (days <= 0) throw new ArgumentException("Количество дней должно быть больше 0");

        return Math.Round(dailyTotal * days * 0.3m, 2);
    }

    public static bool CanRefundDeposit(string bookingStatus) => bookingStatus == "Confirmed";

    public static bool CanConfirmBooking(string bookingStatus) => bookingStatus == "Pending";
}