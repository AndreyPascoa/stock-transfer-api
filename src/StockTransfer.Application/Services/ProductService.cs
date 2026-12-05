using Microsoft.EntityFrameworkCore;
using StockTransfer.Application.Abstractions;
using StockTransfer.Application.Dtos;
using StockTransfer.Application.Exceptions;
using StockTransfer.Domain.Entities;

namespace StockTransfer.Application.Services
{
    public class ProductService
    {
        private readonly IStockTransferDbContext _db;

        public ProductService(IStockTransferDbContext db)
        {
            _db = db;
        }

        public async Task<ProductResponse> CreateAsync(CreateProductRequest request, CancellationToken cancellationToken)
        {
            Product product = new Product(request.Sku, request.Name);

            if (await _db.Products.AnyAsync(existing => existing.Sku == product.Sku, cancellationToken))
                throw new ConflictException($"There is already a product with SKU {product.Sku}.");

            _db.Products.Add(product);
            await _db.SaveChangesAsync(cancellationToken);

            return ProductResponse.From(product);
        }

        public async Task<IReadOnlyList<ProductResponse>> ListAsync(CancellationToken cancellationToken)
        {
            List<Product> products = await _db.Products.AsNoTracking().OrderBy(product => product.Sku).ToListAsync(cancellationToken);
            return products.Select(ProductResponse.From).ToList();
        }
    }
}
