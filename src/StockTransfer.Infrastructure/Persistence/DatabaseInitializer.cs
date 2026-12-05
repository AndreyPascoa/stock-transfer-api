using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using StockTransfer.Infrastructure.Seed;

namespace StockTransfer.Infrastructure.Persistence
{
    public class DatabaseInitializer
    {
        private readonly StockTransferDbContext _db;
        private readonly ILogger<DatabaseInitializer> _logger;

        public DatabaseInitializer(StockTransferDbContext db, ILogger<DatabaseInitializer> logger)
        {
            _db = db;
            _logger = logger;
        }

        public async Task InitializeAsync(bool seedDemoData, CancellationToken cancellationToken = default)
        {
            await _db.Database.EnsureCreatedAsync(cancellationToken);

            if (seedDemoData && !await _db.Stores.AnyAsync(cancellationToken))
            {
                await DemoData.SeedAsync(_db, cancellationToken);
                _logger.LogInformation("Demo stores, products and stock were created.");
            }
        }
    }
}
