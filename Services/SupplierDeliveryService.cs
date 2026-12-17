using JelycoWarehouse.DTOs.SupplierDeliveries;
using JelycoWarehouse.Enums;
using JelycoWarehouse.Interfaces;
using JelycoWarehouse.Models;

namespace JelycoWarehouse.Services
{
    public class SupplierDeliveryService
    {
        private readonly ISupplierDeliveryRepository _deliveryRepo;
        private readonly TransactionService _transactionService;
        private readonly ISupplierRepository _supplierRepo;
        private readonly IItemRepository _itemRepo;

        public SupplierDeliveryService(
            ISupplierDeliveryRepository deliveryRepo,
            ISupplierRepository supplierRepo,
            IItemRepository itemRepo,
            TransactionService transactionService)
        {
            _deliveryRepo = deliveryRepo;
            _supplierRepo = supplierRepo;
            _itemRepo = itemRepo;
            _transactionService = transactionService;
        }

        public async Task<IEnumerable<SupplierDeliveryDto>> GetAllAsync()
        {
            var deliveries = await _deliveryRepo.GetAllAsync();

            return deliveries.Select(d => new SupplierDeliveryDto
            {
                Id = d.Id,
                SupplierId = d.SupplierId,
                SupplierName = d.Supplier?.Name ?? string.Empty,
                DeliveryReference = d.DeliveryReference,
                DeliveryDate = d.DeliveryDate,
                GrandTotal = d.GrandTotal,

                Items = d.Items.Select(i => new SupplierDeliveryItemDto
                {
                    ItemId = i.ItemId,
                    ItemName = i.Item?.Name ?? string.Empty,
                    Quantity = i.Quantity,
                    UnitCost = i.UnitCost,
                    TotalCost = i.TotalCost,
                    ExpiryDate = i.ExpiryDate
                }).ToList()
            });
        }

        public async Task<SupplierDeliveryDto?> GetByIdAsync(int id)
        {
            var delivery = await _deliveryRepo.GetByIdAsync(id);

            if (delivery == null)
                return null;

            return new SupplierDeliveryDto
            {
                Id = delivery.Id,
                SupplierId = delivery.SupplierId,
                SupplierName = delivery.Supplier?.Name ?? string.Empty,
                DeliveryReference = delivery.DeliveryReference,
                DeliveryDate = delivery.DeliveryDate,
                GrandTotal = delivery.GrandTotal,

                Items = delivery.Items.Select(i => new SupplierDeliveryItemDto
                {
                    ItemId = i.ItemId,
                    ItemName = i.Item?.Name ?? string.Empty,
                    Quantity = i.Quantity,
                    UnitCost = i.UnitCost,
                    TotalCost = i.TotalCost,
                    ExpiryDate = i.ExpiryDate
                }).ToList()
            };
        }

        public async Task<SupplierDeliveryDto> AddAsync(
            SupplierDeliveryCreateDto dto)
        {
            dto.DeliveryReference = dto.DeliveryReference.Trim();

            if (string.IsNullOrWhiteSpace(dto.DeliveryReference))
                throw new InvalidOperationException(
                    "Delivery reference is required.");

            if (dto.DeliveryDate.Date < DateTime.Today)
                throw new InvalidOperationException(
                    "Delivery date cannot be in the past.");

            if (await _deliveryRepo.ExistsByReferenceAsync(dto.DeliveryReference))
                throw new InvalidOperationException(
                    "A delivery with this reference already exists.");

            var supplier = await _supplierRepo.GetByIdAsync(dto.SupplierId);

            if (supplier == null)
                throw new KeyNotFoundException(
                    "Supplier not found.");

            if (dto.Items.Count == 0)
                throw new InvalidOperationException(
                    "A delivery must contain at least one item.");

            var delivery = new SupplierDelivery
            {
                SupplierId = dto.SupplierId,
                DeliveryReference = dto.DeliveryReference,
                DeliveryDate = dto.DeliveryDate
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

                if (dtoItem.ExpiryDate.HasValue && dtoItem.ExpiryDate.Value.Date < dto.DeliveryDate.Date)
                {
                    throw new InvalidOperationException(
                        "Expiry date cannot be earlier than the delivery date. Item would already be expired.");
                }

                // Update the item's latest expiry date and cost price
                item.ExpiryDate = dtoItem.ExpiryDate;
                item.CostPrice = dtoItem.UnitCost;

                // Save the updated item
                await _itemRepo.UpdateAsync(item);

                delivery.Items.Add(new SupplierDeliveryItem
                {
                    ItemId = dtoItem.ItemId,
                    Quantity = dtoItem.Quantity,
                    UnitCost = dtoItem.UnitCost,
                    TotalCost = dtoItem.Quantity * dtoItem.UnitCost,
                    ExpiryDate = dtoItem.ExpiryDate
                });
            }

            delivery.GrandTotal =
                delivery.Items.Sum(i => i.TotalCost);

            await _deliveryRepo.AddAsync(delivery);

            foreach (var item in delivery.Items)
            {
                await _transactionService.AddAsync(
                    new Transaction
                    {
                        ItemId = item.ItemId,
                        SupplierDeliveryId = delivery.Id,
                        Quantity = item.Quantity,
                        Type = TransactionType.IN,
                        Date = dto.DeliveryDate
                    });
            }

            return new SupplierDeliveryDto
            {
                Id = delivery.Id,
                SupplierId = delivery.SupplierId,
                SupplierName = supplier.Name,
                DeliveryReference = delivery.DeliveryReference,
                DeliveryDate = delivery.DeliveryDate,
                GrandTotal = delivery.GrandTotal,

                Items = delivery.Items.Select(i => new SupplierDeliveryItemDto
                {
                    ItemId = i.ItemId,
                    ItemName = i.Item?.Name ?? string.Empty,
                    Quantity = i.Quantity,
                    UnitCost = i.UnitCost,
                    TotalCost = i.TotalCost,
                    ExpiryDate = i.ExpiryDate
                }).ToList()
            };
        }

        public async Task DeleteAsync(int id)
        {
            var delivery = await _deliveryRepo.GetByIdAsync(id);

            if (delivery == null)
                throw new Exception("Supplier delivery not found.");

            await _transactionService.DeleteBySupplierDeliveryAsync(id);

            await _deliveryRepo.DeleteAsync(delivery);
        }

        public async Task VoidAsync(int id, string reason)
        {
            if (string.IsNullOrWhiteSpace(reason))
                throw new InvalidOperationException("A void reason is required.");

            var delivery = await _deliveryRepo.GetByIdAsync(id)
                ?? throw new KeyNotFoundException("Supplier delivery not found.");

            if (delivery.IsVoided)
                throw new InvalidOperationException("This delivery is already voided.");

            // Reverse stock (existing helper deletes the related IN transactions)
            await _transactionService.DeleteBySupplierDeliveryAsync(id);

            delivery.IsVoided = true;
            delivery.VoidReason = reason.Trim();
            delivery.VoidedAt = DateTime.UtcNow;

            await _deliveryRepo.UpdateAsync(delivery);
        }
    }
}