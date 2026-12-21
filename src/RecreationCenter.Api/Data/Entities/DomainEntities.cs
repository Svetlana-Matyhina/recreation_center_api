using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace RecreationCenter.Api.Data.Entities;

[Table("categories")]
public class Category
{
    [Key]
    [Column("id_category")]
    public int Id { get; set; }

    [Column("category_name")]
    public string CategoryName { get; set; } = string.Empty;

    [Column("category_price")]
    public decimal CategoryPrice { get; set; }

    [Column("description")]
    public string? Description { get; set; }

    public ICollection<House> Houses { get; set; } = new List<House>();
}

[Table("areas")]
public class Area
{
    [Key]
    [Column("id_areas")]
    public int Id { get; set; }

    [Column("name")]
    public string Name { get; set; } = string.Empty;

    [Column("area_price")]
    public decimal AreaPrice { get; set; }

    public ICollection<House> Houses { get; set; } = new List<House>();
}

[Table("houses")]
public class House
{
    [Key]
    [Column("id_house")]
    public int Id { get; set; }

    [Column("code")]
    public string Code { get; set; } = string.Empty;

    [Column("capacity")]
    public int Capacity { get; set; }

    [Column("house_price")]
    public decimal HousePrice { get; set; }

    [Column("h_category_id")]
    public int CategoryId { get; set; }
    public Category? Category { get; set; }

    [Column("h_id_areas")]
    public int AreaId { get; set; }
    public Area? Area { get; set; }

    public ICollection<Booking> Bookings { get; set; } = new List<Booking>();
}

[Table("users")]
public class User
{
    [Key]
    [Column("id_users")]
    public int Id { get; set; }

    [Column("full_name")]
    public string FullName { get; set; } = string.Empty;

    [Column("birthday")]
    public DateOnly Birthday { get; set; }

    [Column("role")]
    public string Role { get; set; } = "Client";

    [Column("login")]
    public string Login { get; set; } = string.Empty;

    [Column("password")]
    public string Password { get; set; } = string.Empty;

    [Column("is_active")]
    public bool IsActive { get; set; } = true;
}

[Table("additional_options")]
public class AdditionalOption
{
    [Key]
    [Column("id_additional_options")]
    public int Id { get; set; }

    [Column("option_name")]
    public string OptionName { get; set; } = string.Empty;

    [Column("option_price")]
    public decimal OptionPrice { get; set; }

    public ICollection<BookingAdditionalOption> BookingOptions { get; set; } = new List<BookingAdditionalOption>();
}

[Table("bookings")]
public class Booking
{
    [Key]
    [Column("id_bookings")]
    public int Id { get; set; }

    [Column("b_id_house")]
    public int HouseId { get; set; }
    public House? House { get; set; }

    [Column("date_in")]
    public DateOnly DateIn { get; set; }

    [Column("date_out")]
    public DateOnly DateOut { get; set; }

    [Column("deposit")]
    public decimal Deposit { get; set; }

    [Column("deposit_refund")]
    public bool DepositRefund { get; set; }

    [Column("created_at")]
    public DateTime CreatedAt { get; set; } = DateTime.Now;

    [Column("id_users_client")]
    public int ClientId { get; set; }
    public User? Client { get; set; }

    [Column("id_users_employee")]
    public int? EmployeeId { get; set; }
    public User? Employee { get; set; }

    [Column("status")]
    public string Status { get; set; } = "Pending";

    [Column("refund_comment")]
    public string? RefundComment { get; set; }

    public ICollection<BookingAdditionalOption> BookingOptions { get; set; } = new List<BookingAdditionalOption>();
}

[Table("additional_options_has_bookings")]
public class BookingAdditionalOption
{
    [Column("additional_options_id_additional_options")]
    public int AdditionalOptionId { get; set; }
    public AdditionalOption? AdditionalOption { get; set; }

    [Column("bookings_id_bookings")]
    public int BookingId { get; set; }
    public Booking? Booking { get; set; }
}

[Table("audit_logs")]
public class AuditLog
{
    [Key]
    [Column("id_logs")]
    public int Id { get; set; }

    [Column("table_name")]
    public string TableName { get; set; } = string.Empty;

    [Column("record_id")]
    public int RecordId { get; set; }

    [Column("action_type")]
    public string ActionType { get; set; } = string.Empty;

    [Column("action_time")]
    public DateTime ActionTime { get; set; }
}