using JelycoWarehouse.DTOs.Dashboard;
using JelycoWarehouse.Enums;
using JelycoWarehouse.Models;
using Microsoft.EntityFrameworkCore;

namespace JelycoWarehouse.Services
{
    public class TransactionService
    {
        private readonly WarehouseContext _context;
        private readonly IHttpContextAccessor _httpContextAccessor;

        public TransactionService(
            WarehouseContext context,
            IHttpContextAccessor httpContextAccessor)
        {
            _context = context;
            _httpContextAccessor = httpContextAccessor;
        }

        // =========================
        // GET ALL
        // =========================

        public async Task<List<Transaction>> GetAllAsync()
        {
            return await TransactionQuery()
                .OrderByDescending(t => t.Date)
                .ToListAsync();
        }

        // =========================
        // GET BY ID
        // =========================

        public async Task<Transaction?> GetByIdAsync(int id)
        {
            return await TransactionQuery()
                .FirstOrDefaultAsync(t => t.Id == id);
        }

        // =========================
        // ADD
        // =========================

        public async Task AddAsync(Transaction transaction)
        {
            var user = _httpContextAccessor.HttpContext?.User;

            var userId = user?.FindFirst("uid")?.Value;

            if (user?.Identity?.IsAuthenticated != true ||
                string.IsNullOrWhiteSpace(userId))
            {
                throw new UnauthorizedAccessException(
                    "An authenticated user is required to record a transaction.");
            }

            transaction.RecordedByUserId = userId;

            using var dbTransaction =
                await _context.Database.BeginTransactionAsync();

            try
            {
                ValidateTransaction(transaction);

                var item = await _context.Items
                    .FindAsync(transaction.ItemId);

                if (item == null)
                    throw new Exception("Item not found");

                ApplyStockChange(
                    item,
                    transaction.Type,
                    transaction.Quantity);

                _context.Transactions.Add(transaction);

                await _context.SaveChangesAsync();
                await dbTransaction.CommitAsync();
            }
            catch
            {
                await dbTransaction.RollbackAsync();
                throw;
            }
        }

        // =========================
        // UPDATE
        // =========================

        public async Task UpdateAsync(Transaction updated)
        {
            using var dbTransaction =
                await _context.Database.BeginTransactionAsync();

            try
            {
                var existing =
                    await _context.Transactions
                        .AsNoTracking()
                        .FirstOrDefaultAsync(t => t.Id == updated.Id);

                if (existing == null)
                    throw new Exception("Transaction not found");

                ValidateTransaction(updated);

                var oldItem =
                    await _context.Items.FindAsync(existing.ItemId)
                    ?? throw new Exception("Old item not found");

                var newItem =
                    await _context.Items.FindAsync(updated.ItemId)
                    ?? throw new Exception("New item not found");

                ReverseStockChange(
                    oldItem,
                    existing.Type,
                    existing.Quantity);

                ApplyStockChange(
                    newItem,
                    updated.Type,
                    updated.Quantity);

                _context.Transactions.Update(updated);

                await _context.SaveChangesAsync();

                await dbTransaction.CommitAsync();
            }
            catch
            {
                await dbTransaction.RollbackAsync();
                throw;
            }
        }

        // =========================
        // DELETE
        // =========================

        public async Task DeleteAsync(int id)
        {
            using var dbTransaction =
                await _context.Database.BeginTransactionAsync();

            try
            {
                var transaction =
                    await _context.Transactions.FindAsync(id);

                if (transaction == null)
                    throw new Exception("Transaction not found");

                var item =
                    await _context.Items.FindAsync(transaction.ItemId)
                    ?? throw new Exception("Item not found");

                ReverseStockChange(
                    item,
                    transaction.Type,
                    transaction.Quantity);

                _context.Transactions.Remove(transaction);

                await _context.SaveChangesAsync();

                await dbTransaction.CommitAsync();
            }
            catch
            {
                await dbTransaction.RollbackAsync();
                throw;
            }
        }

        // =========================
        // DELETE BY WAREHOUSE RELEASE
        // =========================

        public async Task DeleteByWarehouseReleaseAsync(
            int warehouseReleaseId)
        {
            var transactions = await _context.Transactions
                .Where(t => t.WarehouseReleaseId == warehouseReleaseId)
                .ToListAsync();

            foreach (var transaction in transactions)
            {
                await DeleteAsync(transaction.Id);
            }
        }

        // =========================
        // DELETE BY SUPPLIER DELIVERY
        // =========================

        public async Task DeleteBySupplierDeliveryAsync(
            int supplierDeliveryId)
        {
            var transactions = await _context.Transactions
                .Where(t => t.SupplierDeliveryId == supplierDeliveryId)
                .ToListAsync();

            foreach (var transaction in transactions)
            {
                await DeleteAsync(transaction.Id);
            }
        }

        // =========================
        // FILTER
        // =========================

        public async Task<List<Transaction>> GetFilteredAsync(
                int? itemId,
                TransactionType? type,
                DateTime? startDate,
                DateTime? endDate)
        {
            var query = TransactionQuery();

            if (itemId.HasValue)
                query = query.Where(t => t.ItemId == itemId.Value);

            if (type.HasValue)
                query = query.Where(t => t.Type == type.Value);

            if (startDate.HasValue)
            {
                var start = startDate.Value.Date;

                query = query.Where(t => t.Date >= start);
            }

            if (endDate.HasValue)
            {
                var endExclusive = endDate.Value.Date.AddDays(1);

                query = query.Where(t => t.Date < endExclusive);
            }

            return await query
                .OrderByDescending(t => t.Date)
                .ToListAsync();
        }

        // =========================
        // CURRENT STOCK
        // =========================

        public async Task<int> GetCurrentStockAsync(int itemId)
        {
            var item =
                await _context.Items
                    .FirstOrDefaultAsync(i => i.Id == itemId);

            if (item == null)
                throw new Exception("Item not found");

            return item.Quantity;
        }

        // =========================
        // HELPERS
        // =========================

        private void ValidateTransaction(
            Transaction transaction)
        {
            if (transaction.Quantity <= 0)
                throw new Exception(
                    "Quantity must be greater than zero");

            if (!Enum.IsDefined(
                typeof(TransactionType),
                transaction.Type))
            {
                throw new Exception(
                    "Invalid transaction type");
            }
        }

        private void ApplyStockChange(
            Item item,
            TransactionType type,
            int quantity)
        {
            switch (type)
            {
                case TransactionType.IN:

                    item.Quantity += quantity;

                    break;

                case TransactionType.OUT:

                    if (item.Quantity < quantity)
                        throw new Exception(
                            $"Not enough stock. Available: {item.Quantity}");

                    item.Quantity -= quantity;

                    break;
            }
        }

        private void ReverseStockChange(
            Item item,
            TransactionType type,
            int quantity)
        {
            switch (type)
            {
                case TransactionType.IN:

                    if (item.Quantity < quantity)
                        throw new Exception(
                            "Stock inconsistency detected");

                    item.Quantity -= quantity;

                    break;

                case TransactionType.OUT:

                    item.Quantity += quantity;

                    break;
            }
        }

        private IQueryable<Transaction> TransactionQuery()
        {
            return _context.Transactions
                .Include(t => t.Item)
                .Include(t => t.RecordedByUser)
                .Include(t => t.SupplierDelivery)
                .Include(t => t.WarehouseRelease)
                .Include(t => t.InventoryAdjustment);
        }

        /// <summary>
        /// Returns the stock quantity of an item as of a specific date
        /// (all IN transactions on or before the date minus all OUT transactions on or before the date).
        /// </summary>
        public async Task<int> GetStockAsOfAsync(int itemId, DateTime asOfDate)
        {
            var transactions = await _context.Transactions
                .Where(t => t.ItemId == itemId && t.Date.Date <= asOfDate.Date)
                .ToListAsync();

            int stock = 0;

            foreach (var t in transactions)
            {
                if (t.Type == TransactionType.IN)
                    stock += t.Quantity;
                else if (t.Type == TransactionType.OUT)
                    stock -= t.Quantity;
            }

            return stock;
        }
    }
}