using BookingService.Application.Interfaces;
using BookingService.Infrastructure.Persistence;
using BookingService.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace BookingService.Infrastructure;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? "Host=localhost;Port=5432;Database=bookingdb;Username=postgres;Password=postgres";

        services.AddDbContext<BookingDbContext>(options => options.UseNpgsql(connectionString));

        services.AddScoped<IBookingService, Services.BookingService>();
        services.AddScoped<IAuthService, AuthService>();

        return services;
    }
}
