using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using CoachMate.Infrastructure.Persistence;

namespace CoachMate.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("CoachMateDb");
        if (string.IsNullOrWhiteSpace(connectionString))
            throw new InvalidOperationException("ConnectionStrings:CoachMateDb is required. Configure it with User Secrets or an environment variable.");

        services.AddDbContext<ApplicationDbContext>(options => options.UseMySQL(connectionString));
        return services;
    }
}
