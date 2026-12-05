using Microsoft.AspNetCore.Mvc;
using StockTransfer.Application.Dtos;
using StockTransfer.Application.Services;

namespace StockTransfer.Api.Controllers
{
    [ApiController]
    [Route("api/stores")]
    public class StoresController : ControllerBase
    {
        private readonly StoreService _storeService;
        private readonly StockService _stockService;

        public StoresController(StoreService storeService, StockService stockService)
        {
            _storeService = storeService;
            _stockService = stockService;
        }

        [HttpPost]
        public async Task<ActionResult<StoreResponse>> Create(CreateStoreRequest request, CancellationToken cancellationToken)
        {
            StoreResponse store = await _storeService.CreateAsync(request, cancellationToken);
            return CreatedAtAction(nameof(GetStock), new { storeId = store.Id }, store);
        }

        [HttpGet]
        public Task<IReadOnlyList<StoreResponse>> List(CancellationToken cancellationToken)
        {
            return _storeService.ListAsync(cancellationToken);
        }

        [HttpGet("{storeId:int}/stock")]
        public Task<IReadOnlyList<StockItemResponse>> GetStock(int storeId, CancellationToken cancellationToken)
        {
            return _stockService.GetByStoreAsync(storeId, cancellationToken);
        }

        /// <summary>Sets the counted quantity and the minimum of a product in the store.</summary>
        [HttpPut("{storeId:int}/stock/{productId:int}")]
        public Task<StockItemResponse> SetStock(int storeId, int productId, SetStockRequest request, CancellationToken cancellationToken)
        {
            return _stockService.SetAsync(storeId, productId, request, cancellationToken);
        }
    }
}
