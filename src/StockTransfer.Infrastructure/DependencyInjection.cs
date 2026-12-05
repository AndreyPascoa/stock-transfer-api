using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using StockTransfer.Application.Abstractions;
using StockTransfer.Infrastructure.Persistence;

namespace StockTransfer.Infrastructure
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
        {
            string provider = configuration["Database:Provider"] ?? "Sqlite";
            string connectionString = configuration.GetConnectionString("StockTransfer")
                ?? throw new InvalidOperationException("Connection string 'StockTransfer' is missing.");

            services.AddDbContext<StockTransferDbContext>(options =>
            {
                if (provider.Equals("SqlServer", StringComparison.OrdinalIgnoreCase))
                    options.UseSqlServer(connectionString, sql => sql.EnableRetryOnFailure());
                else
                    options.UseSqlite(connectionString);
            });

            services.AddScoped<IStockTransferDbContext>(provider => provider.GetRequiredService<StockTransferDbContext>());
            services.AddScoped<DatabaseInitializer>();

            return services;
        }
    }
}
