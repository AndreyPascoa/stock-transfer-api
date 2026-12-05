using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using StockTransfer.Domain.Entities;
using StockTransfer.Infrastructure.Persistence;

namespace StockTransfer.IntegrationTests
{
    public class ConcurrencyTests : IClassFixture<ApiFactory>
    {
        private readonly ApiFactory _factory;

        public ConcurrencyTests(ApiFactory factory)
        {
            _factory = factory;
        }

        [Fact]
        public async Task TwoApprovalsCannotReserveTheSameUnits()
        {
            int stockId = await CreateStockAsync(quantity: 10);

            using IServiceScope first = _factory.Services.CreateScope();
            using IServiceScope second = _factory.Services.CreateScope();
            StockTransferDbContext firstContext = first.ServiceProvider.GetRequiredService<StockTransferDbContext>();
            StockTransferDbContext secondContext = second.ServiceProvider.GetRequiredService<StockTransferDbContext>();

            StockItem firstCopy = await firstContext.StockItems.SingleAsync(item => item.Id == stockId);
            StockItem secondCopy = await secondContext.StockItems.SingleAsync(item => item.Id == stockId);

            firstCopy.Reserve(8);
            secondCopy.Reserve(8);

            await firstContext.SaveChangesAsync();
            await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => secondContext.SaveChangesAsync());
        }

        private async Task<int> CreateStockAsync(int quantity)
        {
            using IServiceScope scope = _factory.Services.CreateScope();
            StockTransferDbContext context = scope.ServiceProvider.GetRequiredService<StockTransferDbContext>();

            Store store = new Store(Guid.NewGuid().ToString("N")[..8], "Concurrency store", "Sorocaba");
            Product product = new Product(Guid.NewGuid().ToString("N")[..10], "Concurrency product");
            context.Stores.Add(store);
            context.Products.Add(product);
            await context.SaveChangesAsync();

            StockItem stock = new StockItem(store.Id, product.Id, quantity, minimumQuantity: 0);
            context.StockItems.Add(stock);
            await context.SaveChangesAsync();

            return stock.Id;
        }
    }
}
