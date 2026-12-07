using Microsoft.AspNetCore.Mvc;
using StockTransfer.Application.Dtos;
using StockTransfer.Application.Services;

namespace StockTransfer.Api.Controllers
{
    [ApiController]
    [Route("api/products")]
    public class ProductsController : ControllerBase
    {
        private readonly ProductService _productService;
        private readonly StockService _stockService;

        public ProductsController(ProductService productService, StockService stockService)
        {
            _productService = productService;
            _stockService = stockService;
        }

        [HttpPost]
        public async Task<ActionResult<ProductResponse>> Create(CreateProductRequest request, CancellationToken cancellationToken)
        {
            ProductResponse product = await _productService.CreateAsync(request, cancellationToken);
            return Created($"/api/products/{product.Id}", product);
        }

        [HttpGet]
        public Task<IReadOnlyList<ProductResponse>> List(CancellationToken cancellationToken)
        {
            return _productService.ListAsync(cancellationToken);
        }

        [HttpGet("{productId:int}/stock")]
        public Task<IReadOnlyList<ProductStockResponse>> GetStock(int productId, CancellationToken cancellationToken)
        {
            return _stockService.GetByProductAsync(productId, cancellationToken);
        }
    }
}
