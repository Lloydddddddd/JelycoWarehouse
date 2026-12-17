using JelycoWarehouse.DTOs.SupplierDeliveries;
using System.ComponentModel.DataAnnotations;

public class SupplierDeliveryDto
{
    public int Id { get; set; }

    public int SupplierId { get; set; }

    public string SupplierName { get; set; } = string.Empty;

    public string DeliveryReference { get; set; } = string.Empty;

    public DateTime DeliveryDate { get; set; }

    // Total amount of the delivery
    public decimal GrandTotal { get; set; }

    public List<SupplierDeliveryItemDto> Items { get; set; } = new();

    public bool IsVoided { get; set; } = false;

    [MaxLength(500)]
    public string? VoidReason { get; set; }

    public DateTime? VoidedAt { get; set; }
}