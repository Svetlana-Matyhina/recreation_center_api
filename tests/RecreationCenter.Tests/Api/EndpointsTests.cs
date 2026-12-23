using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using RecreationCenter.Api.Contracts;
using RecreationCenter.Api.Data;
using RecreationCenter.Api.Data.Entities;
using RecreationCenter.Api.Services;
using Xunit;

namespace RecreationCenter.Tests.Api;

public class EndpointsTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public EndpointsTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    private string CreateTokenForRole(string role, int userId = 1)
    {
        var jwtService = new JwtTokenService();
        return jwtService.GenerateToken(new User
        {
            Id = userId,
            Login = $"user_{role.ToLower()}",
            Role = role,
            FullName = $"Тестовый {role}"
        });
    }

    [Fact]
    public async Task CreateCategory_WithoutToken_Returns401Unauthorized() // T-11
    {
        _client.DefaultRequestHeaders.Authorization = null;
        var req = new CreateCategoryRequest("Эконом", 500m, "Базовый дом");

        var response = await _client.PostAsJsonAsync("/api/categories", req);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task CreateCategory_WithClientRole_Returns403Forbidden() // T-12
    {
        _client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", CreateTokenForRole("Client"));
        var req = new CreateCategoryRequest("VIP", 5000m, "Коттедж");

        var response = await _client.PostAsJsonAsync("/api/categories", req);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task CreateCategory_InvalidData_Returns400BadRequest() // T-10
    {
        _client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", CreateTokenForRole("Admin"));
        var req = new CreateCategoryRequest("", -50m, null);

        var response = await _client.PostAsJsonAsync("/api/categories", req);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Categories_FullCrudLifecycle_Returns201_200_204() // T-09 и T-14
    {
        _client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", CreateTokenForRole("Admin"));

        // 1. Create -> 201 Created
        var createResp = await _client.PostAsJsonAsync("/api/categories",
            new CreateCategoryRequest("Комфорт Плюс", 1500m, "Улучшенный"));
        Assert.Equal(HttpStatusCode.Created, createResp.StatusCode);

        var created = await createResp.Content.ReadFromJsonAsync<CategoryDto>();
        Assert.NotNull(created);
        Assert.True(created!.Id > 0);

        // 2. Update -> 200 OK
        var updateResp = await _client.PutAsJsonAsync($"/api/categories/{created.Id}",
            new UpdateCategoryRequest("Комфорт Макс", 2000m, "Обновлённый"));
        Assert.Equal(HttpStatusCode.OK, updateResp.StatusCode);

        // 3. Delete -> 204 No Content
        var deleteResp = await _client.DeleteAsync($"/api/categories/{created.Id}");
        Assert.Equal(HttpStatusCode.NoContent, deleteResp.StatusCode);
    }

    [Fact]
    public async Task GetHouseById_NonExistent_Returns404NotFound() // T-13
    {
        var response = await _client.GetAsync("/api/houses/9999");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

   [Fact]
    public async Task CreateBooking_OverlappingDates_Returns409Conflict() // T-15
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var cat = new Category { CategoryName = "ТестКат_" + Guid.NewGuid(), CategoryPrice = 1000m };
        var area = new Area { Name = "ТестЗона_" + Guid.NewGuid(), AreaPrice = 500m };
        var user = new User
        {
            FullName = "Гость",
            Login = "guest_" + Guid.NewGuid(),
            Password = "123",
            Role = "Client",
            Birthday = new DateOnly(1995, 1, 1)
        };
        db.Categories.Add(cat);
        db.Areas.Add(area);
        db.Users.Add(user);
        await db.SaveChangesAsync();

        var house = new House
        {
            Code = "Т-" + Guid.NewGuid().ToString()[..4],
            Capacity = 4,
            HousePrice = 5000m,
            CategoryId = cat.Id,
            AreaId = area.Id
        };
        db.Houses.Add(house);
        await db.SaveChangesAsync();

        var startDate = DateOnly.FromDateTime(DateTime.Today.AddDays(10));
        var endDate = DateOnly.FromDateTime(DateTime.Today.AddDays(15));

        db.Bookings.Add(new Booking
        {
            HouseId = house.Id,
            ClientId = user.Id,
            DateIn = startDate,
            DateOut = endDate,
            Deposit = 5000m,
            Status = "Confirmed"
        });
        await db.SaveChangesAsync();

        _client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", CreateTokenForRole("Client", user.Id));

        var conflictReq = new CreateBookingRequest(
            house.Id,
            startDate.AddDays(2),
            endDate.AddDays(-1),
            null,
            null);

        var response = await _client.PostAsJsonAsync("/api/bookings", conflictReq);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

 [Fact]
    public async Task GetBookingsSummaryReport_WithManagerRole_Returns200AndStats() // T-16
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var cat = new Category { CategoryName = "ЛюксОтчёт_" + Guid.NewGuid(), CategoryPrice = 2000m };
        var area = new Area { Name = "БерегОтчёт_" + Guid.NewGuid(), AreaPrice = 500m };
        var user = new User { FullName = "Клиент", Login = "rep_" + Guid.NewGuid(), Password = "123", Role = "Client", Birthday = new DateOnly(1990, 5, 5) };
        db.Categories.Add(cat);
        db.Areas.Add(area);
        db.Users.Add(user);
        await db.SaveChangesAsync();

        var house = new House { Code = "Р-" + Guid.NewGuid().ToString()[..4], Capacity = 4, HousePrice = 6000m, CategoryId = cat.Id, AreaId = area.Id };
        db.Houses.Add(house);
        await db.SaveChangesAsync();

        db.Bookings.Add(new Booking
        {
            HouseId = house.Id,
            ClientId = user.Id,
            DateIn = new DateOnly(2027, 10, 1),
            DateOut = new DateOnly(2027, 10, 5),
            Deposit = 9000m,
            Status = "Completed"
        });
        await db.SaveChangesAsync();

        _client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", CreateTokenForRole("Manager"));

        var response = await _client.GetAsync("/api/reports/bookings-summary?from=2027-01-01&to=2027-12-31");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var items = await response.Content.ReadFromJsonAsync<List<BookingsSummaryReportItem>>();
        Assert.NotNull(items);
    }
}