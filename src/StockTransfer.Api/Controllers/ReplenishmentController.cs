using Microsoft.AspNetCore.Mvc;
using StockTransfer.Application.Dtos;
using StockTransfer.Application.Services;

namespace StockTransfer.Api.Controllers
{
    [ApiController]
    [Route("api/replenishment")]
    public class ReplenishmentController : ControllerBase
    {
        private readonly ReplenishmentService _replenishmentService;

        public ReplenishmentController(ReplenishmentService replenishmentService)
        {
            _replenishmentService = replenishmentService;
        }

        /// <summary>Stores below their minimum and which stores can send the missing units.</summary>
        [HttpGet("suggestions")]
        public Task<IReadOnlyList<ReplenishmentSuggestionResponse>> GetSuggestions([FromQuery] int? productId, CancellationToken cancellationToken)
        {
            return _replenishmentService.GetSuggestionsAsync(productId, cancellationToken);
        }
    }
}
