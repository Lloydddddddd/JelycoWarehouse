using JelycoWarehouse.DTOs.Dashboard;
using JelycoWarehouse.DTOs.Transactions;
using JelycoWarehouse.Enums;
using JelycoWarehouse.Models;
using JelycoWarehouse.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace JelycoWarehouse.Controllers
{
    [Authorize(
        AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme,
        Roles = "Admin,Manager,Staff,Viewer"
    )]
    [Route("api/[controller]")]
    [ApiController]
    public class TransactionsController : ControllerBase
    {
        private readonly TransactionService _transactionService;

        public TransactionsController(TransactionService transactionService)
        {
            _transactionService = transactionService;
        }

        // GET: api/transactions
        [HttpGet]
        public async Task<ActionResult<IEnumerable<TransactionDto>>>
            GetTransactions()
        {
            var transactions = await _transactionService.GetAllAsync();

            return Ok(transactions.Select(MapTransaction));
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<TransactionDto>> GetTransaction(int id)
        {
            var transaction = await _transactionService.GetByIdAsync(id);

            if (transaction == null)
                return NotFound();

            return Ok(MapTransaction(transaction));
        }

        // POST: api/transactions
        [Authorize(
            AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme,
            Roles = "Admin,Manager,Staff"
        )]
        [HttpPost]
        public async Task<ActionResult<TransactionDto>> PostTransaction(TransactionCreateDto dto)
        {
            var transaction = new Transaction
            {
                ItemId = dto.ItemId,
                Quantity = dto.Quantity,
                Type = dto.Type,
                Date = DateTime.UtcNow
            };

            await _transactionService.AddAsync(transaction);

            var savedTransaction =
                await _transactionService.GetByIdAsync(transaction.Id);

            return CreatedAtAction(
                nameof(GetTransaction),
                new { id = transaction.Id },
                MapTransaction(savedTransaction ?? transaction));
        }

        // PUT: api/transactions/5
        [Authorize(
            AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme,
            Roles = "Admin,Manager"
        )]
        [HttpPut("{id}")]
        public async Task<IActionResult> PutTransaction(int id, TransactionUpdateDto dto)
        {
            var transaction = await _transactionService.GetByIdAsync(id);

            if (transaction == null)
                return NotFound();

            transaction.ItemId = dto.ItemId;
            transaction.Quantity = dto.Quantity;
            transaction.Type = dto.Type;
            transaction.Date = dto.Date;

            await _transactionService.UpdateAsync(transaction);

            return NoContent();
        }

        // GET: api/transactions/filter
        [HttpGet("filter")]
        public async Task<ActionResult<IEnumerable<TransactionDto>>> Filter(
            int? itemId,
            TransactionType? type,
            DateTime? startDate,
            DateTime? endDate)
        {
            if (startDate.HasValue &&
                endDate.HasValue &&
                startDate.Value.Date > endDate.Value.Date)
            {
                return BadRequest(new
                {
                    message = "Start date cannot be after end date."
                });
            }

            var transactions = await _transactionService.GetFilteredAsync(
                itemId,
                type,
                startDate,
                endDate);

            return Ok(transactions.Select(MapTransaction));
        }

        // DELETE: api/transactions/5
        [Authorize(
            AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme,
            Roles = "Admin,Manager"
        )]
        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            await _transactionService.DeleteAsync(id);

            return NoContent();
        }

        private static TransactionDto MapTransaction(Transaction t)
        {
            return new TransactionDto
            {
                Id = t.Id,
                ItemId = t.ItemId,
                ItemName = t.Item?.Name ?? string.Empty,
                Quantity = t.Quantity,
                Type = t.Type.ToString(),
                Date = t.Date,

                RecordedBy =
                    !string.IsNullOrWhiteSpace(t.RecordedByUser?.FullName)
                        ? t.RecordedByUser.FullName
                        : t.RecordedByUser?.UserName ?? "Not recorded",

                Reference =
                    t.SupplierDelivery?.DeliveryReference
                    ?? t.WarehouseRelease?.ReleaseReference
                    ?? t.InventoryAdjustment?.AdjustmentReference
                    ?? "-"
            };
        }
    }
}