using JelycoWarehouse.DTOs.WarehouseReleases;
using JelycoWarehouse.Enums;
using JelycoWarehouse.Interfaces;
using JelycoWarehouse.Models;

namespace JelycoWarehouse.Services
{
    public class WarehouseReleaseService
    {
        private readonly IWarehouseReleaseRepository _releaseRepo;
        private readonly TransactionService _transactionService;
        private readonly IItemRepository _itemRepo;

        public WarehouseReleaseService(
            IWarehouseReleaseRepository releaseRepo,
            IItemRepository itemRepo,
            TransactionService transactionService)
        {
            _releaseRepo = releaseRepo;
            _itemRepo = itemRepo;
            _transactionService = transactionService;
        }

        public async Task<IEnumerable<WarehouseReleaseDto>> GetAllAsync()
        {
            var releases = await _releaseRepo.GetAllAsync();

            return releases.Select(r => new WarehouseReleaseDto
            {
                Id = r.Id,
                ReleaseReference = r.ReleaseReference,
                ReleaseDate = r.ReleaseDate,
                Destination = r.Destination,
                GrandTotal = r.GrandTotal,
                IsVoided = r.IsVoided,
                VoidReason = r.VoidReason,

                Items = r.Items.Select(i => new WarehouseReleaseItemDto
                {
                    ItemId = i.ItemId,
                    ItemName = i.Item?.Name ?? string.Empty,
                    Quantity = i.Quantity,
                    UnitCost = i.UnitCost,
                    TotalCost = i.TotalCost
                }).ToList()
            });
        }

        public async Task<WarehouseReleaseDto?> GetByIdAsync(int id)
        {
            var release = await _releaseRepo.GetByIdAsync(id);

            if (release == null)
                return null;

            return new WarehouseReleaseDto
            {
                Id = release.Id,
                ReleaseReference = release.ReleaseReference,
                ReleaseDate = release.ReleaseDate,
                Destination = release.Destination,
                GrandTotal = release.GrandTotal,
                IsVoided = release.IsVoided,
                VoidReason = release.VoidReason,

                Items = release.Items.Select(i => new WarehouseReleaseItemDto
                {
                    ItemId = i.ItemId,
                    ItemName = i.Item?.Name ?? string.Empty,
                    Quantity = i.Quantity,
                    UnitCost = i.UnitCost,
                    TotalCost = i.TotalCost
                }).ToList()
            };
        }

        public async Task<WarehouseReleaseDto> AddAsync(
            WarehouseReleaseCreateDto dto)
        {
            dto.Destination = dto.Destination.Trim();

            if (string.IsNullOrWhiteSpace(dto.Destination))
                throw new InvalidOperationException(
                    "Destination is required.");

            if (dto.ReleaseDate.Date < DateTime.Today)
                throw new InvalidOperationException(
                    "Release date cannot be in the past.");

            if (dto.Items.Count == 0)
                throw new InvalidOperationException(
                    "A warehouse release must contain at least one item.");

            var release = new WarehouseRelease
            {
                ReleaseReference = await GenerateReleaseReferenceAsync(),
                ReleaseDate = dto.ReleaseDate,
                Destination = dto.Destination
            };

            foreach (var dtoItem in dto.Items)
            {
                var item = await _itemRepo.GetByIdAsync(dtoItem.ItemId);

                if (item == null)
                    throw new KeyNotFoundException(
                        $"Item {dtoItem.ItemId} was not found.");

                if (dtoItem.Quantity <= 0)
                    throw new InvalidOperationException(
                        "Quantity must be greater than zero.");

                if (dtoItem.UnitCost < 0)
                    throw new InvalidOperationException(
                        "Unit cost cannot be negative.");

                var currentStock = await _transactionService.GetCurrentStockAsync(dtoItem.ItemId);

                if (currentStock < dtoItem.Quantity)
                {
                    throw new InvalidOperationException(
                        $"Not enough stock for item '{item.Name}'. Available: {currentStock}, Requested: {dtoItem.Quantity}.");
                }

                // Date-aware check: stock must have been available on/before the release date
                var stockAsOfReleaseDate = await _transactionService
                    .GetStockAsOfAsync(dtoItem.ItemId, dto.ReleaseDate);

                if (stockAsOfReleaseDate < dtoItem.Quantity)
                {
                    throw new InvalidOperationException(
                        $"Cannot release item '{item.Name}' on {dto.ReleaseDate:yyyy-MM-dd}. " +
                        $"Only {stockAsOfReleaseDate} unit(s) were available on or before that date.");
                }

                release.Items.Add(new WarehouseReleaseItem
                {
                    ItemId = dtoItem.ItemId,
                    Quantity = dtoItem.Quantity,
                    UnitCost = dtoItem.UnitCost,
                    TotalCost = dtoItem.Quantity * dtoItem.UnitCost
                });
            }

            release.GrandTotal = release.Items.Sum(i => i.TotalCost);

            await _releaseRepo.AddAsync(release);

            foreach (var item in release.Items)
            {
                await _transactionService.AddAsync(
                    new Transaction
                    {
                        ItemId = item.ItemId,
                        WarehouseReleaseId = release.Id,
                        Quantity = item.Quantity,
                        Type = TransactionType.OUT,
                        Date = release.ReleaseDate
                    });
            }

            return new WarehouseReleaseDto
            {
                Id = release.Id,
                ReleaseReference = release.ReleaseReference,
                ReleaseDate = release.ReleaseDate,
                Destination = release.Destination,
                GrandTotal = release.GrandTotal,

                Items = release.Items.Select(i => new WarehouseReleaseItemDto
                {
                    ItemId = i.ItemId,
                    ItemName = string.Empty,
                    Quantity = i.Quantity,
                    UnitCost = i.UnitCost,
                    TotalCost = i.TotalCost
                }).ToList()
            };
        }

        // =========================
        // DELETE
        // =========================

        public async Task DeleteAsync(int id)
        {
            var release = await _releaseRepo.GetByIdAsync(id);

            if (release == null)
                throw new KeyNotFoundException("Warehouse release not found.");

            // Reverse stock by deleting the generated OUT transactions
            await _transactionService.DeleteByWarehouseReleaseAsync(id);

            // Delete the warehouse release and its items
            await _releaseRepo.DeleteAsync(release);
        }

        private async Task<string> GenerateReleaseReferenceAsync()
        {
            var releases = await _releaseRepo.GetAllAsync();

            if (!releases.Any())
                return "WR-0001";

            var maxNumber = releases
                .Select(r =>
                {
                    var numberPart = r.ReleaseReference
                        .Replace("WR-", "");

                    return int.TryParse(numberPart, out var number)
                        ? number
                        : 0;
                })
                .Max();

            return $"WR-{(maxNumber + 1):D4}";
        }

        public async Task VoidAsync(int id, string reason)
        {
            if (string.IsNullOrWhiteSpace(reason))
                throw new InvalidOperationException("A void reason is required.");

            var release = await _releaseRepo.GetByIdAsync(id)
                ?? throw new KeyNotFoundException("Warehouse release not found.");

            if (release.IsVoided)
                throw new InvalidOperationException("This release is already voided.");

            // Reverse stock (existing helper deletes the related OUT transactions)
            await _transactionService.DeleteByWarehouseReleaseAsync(id);

            release.IsVoided = true;
            release.VoidReason = reason.Trim();
            release.VoidedAt = DateTime.UtcNow;

            await _releaseRepo.UpdateAsync(release);
        }
    }
}