using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using RecreationCenter.Api.Data;

namespace RecreationCenter.Tests.Api;

public class CustomWebApplicationFactory : WebApplicationFactory<Program>
{
    private readonly string _dbName = "TestDb_" + Guid.NewGuid();

    public CustomWebApplicationFactory()
    {
        Environment.SetEnvironmentVariable("JWT_SECRET", "SuperSecretTestKey_AtLeast32CharactersLong_2026!");
        Environment.SetEnvironmentVariable("JWT_ISSUER", "RecreationCenterApi");
        Environment.SetEnvironmentVariable("JWT_AUDIENCE", "RecreationCenterClient");
        Environment.SetEnvironmentVariable("JWT_EXPIRES_MINUTES", "60");
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureServices(services =>
        {
            services.RemoveAll(typeof(DbContextOptions<AppDbContext>));
            services.RemoveAll(typeof(DbContextOptions));
            services.RemoveAll(typeof(AppDbContext));
            services.RemoveAll(typeof(IDbContextOptionsConfiguration<AppDbContext>));

            services.AddDbContext<AppDbContext>(options =>
                options.UseInMemoryDatabase(_dbName));
        });
    }
}