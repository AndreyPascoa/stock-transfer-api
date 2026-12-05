using Microsoft.AspNetCore.Mvc;
using StockTransfer.Application.Dtos;
using StockTransfer.Application.Services;
using StockTransfer.Domain.Entities;

namespace StockTransfer.Api.Controllers
{
    [ApiController]
    [Route("api/transfers")]
    public class TransfersController : ControllerBase
    {
        private readonly TransferService _transferService;

        public TransfersController(TransferService transferService)
        {
            _transferService = transferService;
        }

        [HttpPost]
        public async Task<ActionResult<TransferResponse>> Create(CreateTransferRequest request, CancellationToken cancellationToken)
        {
            TransferResponse transfer = await _transferService.CreateAsync(request, cancellationToken);
            return CreatedAtAction(nameof(Get), new { id = transfer.Id }, transfer);
        }

        [HttpGet]
        public Task<IReadOnlyList<TransferResponse>> List([FromQuery] TransferStatus? status, [FromQuery] int? storeId, CancellationToken cancellationToken)
        {
            return _transferService.ListAsync(status, storeId, cancellationToken);
        }

        [HttpGet("{id:int}")]
        public Task<TransferResponse> Get(int id, CancellationToken cancellationToken)
        {
            return _transferService.GetAsync(id, cancellationToken);
        }

        [HttpPost("{id:int}/approve")]
        public Task<TransferResponse> Approve(int id, CancellationToken cancellationToken)
        {
            return _transferService.ApproveAsync(id, cancellationToken);
        }

        [HttpPost("{id:int}/ship")]
        public Task<TransferResponse> Ship(int id, CancellationToken cancellationToken)
        {
            return _transferService.ShipAsync(id, cancellationToken);
        }

        [HttpPost("{id:int}/receive")]
        public Task<TransferResponse> Receive(int id, CancellationToken cancellationToken)
        {
            return _transferService.ReceiveAsync(id, cancellationToken);
        }

        [HttpPost("{id:int}/reject")]
        public Task<TransferResponse> Reject(int id, RejectTransferRequest request, CancellationToken cancellationToken)
        {
            return _transferService.RejectAsync(id, request, cancellationToken);
        }

        [HttpPost("{id:int}/cancel")]
        public Task<TransferResponse> Cancel(int id, CancellationToken cancellationToken)
        {
            return _transferService.CancelAsync(id, cancellationToken);
        }
    }
}
