using System.ComponentModel.DataAnnotations;

namespace JelycoWarehouse.DTOs.Common
{
    public class VoidRequestDto
    {
        [Required]
        [MaxLength(500)]
        public string Reason { get; set; } = string.Empty;
    }
}