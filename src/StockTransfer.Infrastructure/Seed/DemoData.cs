using StockTransfer.Domain.Entities;
using StockTransfer.Infrastructure.Persistence;

namespace StockTransfer.Infrastructure.Seed
{
    /// <summary>A small store network so the API can be explored right after it starts.</summary>
    public static class DemoData
    {
        public static async Task SeedAsync(StockTransferDbContext db, CancellationToken cancellationToken)
        {
            Store sorocabaCentro = new Store("SOR01", "Sorocaba Centro", "Sorocaba");
            Store sorocabaCampolim = new Store("SOR02", "Sorocaba Campolim", "Sorocaba");
            Store votorantim = new Store("VOT01", "Votorantim", "Votorantim");
            Store itu = new Store("ITU01", "Itu", "Itu");
            Store saoPaulo = new Store("SPO01", "Sao Paulo Lapa", "Sao Paulo");

            Product cement = new Product("CEM-50", "Portland Cement 50kg");
            Product adhesive = new Product("ARG-20", "Tile Adhesive 20kg");
            Product tile = new Product("POR-6060", "Porcelain Tile 60x60 (box)");
            Product pipe = new Product("PVC-100", "PVC Pipe 100mm 6m");
            Product paint = new Product("PNT-18", "Acrylic Paint 18L");

            db.Stores.AddRange(sorocabaCentro, sorocabaCampolim, votorantim, itu, saoPaulo);
            db.Products.AddRange(cement, adhesive, tile, pipe, paint);
            await db.SaveChangesAsync(cancellationToken);

            db.StockItems.AddRange(
                new StockItem(sorocabaCentro.Id, cement.Id, 320, 100),
                new StockItem(sorocabaCampolim.Id, cement.Id, 40, 80),
                new StockItem(votorantim.Id, cement.Id, 150, 60),
                new StockItem(itu.Id, cement.Id, 20, 60),
                new StockItem(saoPaulo.Id, cement.Id, 500, 200),

                new StockItem(sorocabaCentro.Id, adhesive.Id, 60, 40),
                new StockItem(sorocabaCampolim.Id, adhesive.Id, 110, 40),
                new StockItem(itu.Id, adhesive.Id, 10, 30),

                new StockItem(sorocabaCentro.Id, tile.Id, 45, 30),
                new StockItem(votorantim.Id, tile.Id, 5, 20),
                new StockItem(saoPaulo.Id, tile.Id, 200, 50),

                new StockItem(sorocabaCentro.Id, pipe.Id, 80, 30),
                new StockItem(itu.Id, pipe.Id, 35, 20),

                new StockItem(sorocabaCampolim.Id, paint.Id, 12, 15),
                new StockItem(saoPaulo.Id, paint.Id, 90, 30));

            await db.SaveChangesAsync(cancellationToken);
        }
    }
}
