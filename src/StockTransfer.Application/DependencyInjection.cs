using Microsoft.Extensions.DependencyInjection;
using StockTransfer.Application.Replenishment;
using StockTransfer.Application.Services;

namespace StockTransfer.Application
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddApplication(this IServiceCollection services)
        {
            services.AddScoped<StoreService>();
            services.AddScoped<ProductService>();
            services.AddScoped<StockService>();
            services.AddScoped<TransferService>();
            services.AddScoped<ReplenishmentService>();
            services.AddSingleton<ReplenishmentPlanner>();
            services.AddSingleton(TimeProvider.System);

            return services;
        }
    }
}
