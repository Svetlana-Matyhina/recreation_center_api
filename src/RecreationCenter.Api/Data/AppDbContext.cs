using Microsoft.EntityFrameworkCore;
using RecreationCenter.Api.Data.Entities;

namespace RecreationCenter.Api.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Area> Areas => Set<Area>();
    public DbSet<House> Houses => Set<House>();
    public DbSet<User> Users => Set<User>();
    public DbSet<AdditionalOption> AdditionalOptions => Set<AdditionalOption>();
    public DbSet<Booking> Bookings => Set<Booking>();
    public DbSet<BookingAdditionalOption> BookingAdditionalOptions => Set<BookingAdditionalOption>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<BookingAdditionalOption>()
            .HasKey(x => new { x.AdditionalOptionId, x.BookingId });

        modelBuilder.Entity<BookingAdditionalOption>()
            .HasOne(x => x.Booking)
            .WithMany(b => b.BookingOptions)
            .HasForeignKey(x => x.BookingId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<BookingAdditionalOption>()
            .HasOne(x => x.AdditionalOption)
            .WithMany(o => o.BookingOptions)
            .HasForeignKey(x => x.AdditionalOptionId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<House>()
            .HasOne(h => h.Category)
            .WithMany(c => c.Houses)
            .HasForeignKey(h => h.CategoryId);

        modelBuilder.Entity<House>()
            .HasOne(h => h.Area)
            .WithMany(a => a.Houses)
            .HasForeignKey(h => h.AreaId);

        modelBuilder.Entity<Booking>()
            .HasOne(b => b.House)
            .WithMany(h => h.Bookings)
            .HasForeignKey(b => b.HouseId);

        modelBuilder.Entity<Booking>()
            .HasOne(b => b.Client)
            .WithMany()
            .HasForeignKey(b => b.ClientId);

        modelBuilder.Entity<Booking>()
            .HasOne(b => b.Employee)
            .WithMany()
            .HasForeignKey(b => b.EmployeeId);
    }

        protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<DateOnly>()
            .HaveConversion<DateOnlyConverter>()
            .HaveColumnType("date");
    }
}

public class DateOnlyConverter : Microsoft.EntityFrameworkCore.Storage.ValueConversion.ValueConverter<DateOnly, DateTime>
{
    public DateOnlyConverter() : base(
        d => d.ToDateTime(TimeOnly.MinValue),
        dt => DateOnly.FromDateTime(dt))
    { }
}