using JelycoWarehouse.Models;

namespace JelycoWarehouse.Interfaces
{
    public interface IItemRepository
    {
        Task<IEnumerable<Item>> GetAllAsync();
        Task<int> CountActiveAsync();
        Task<bool> BrandExistsAsync(int brandId);
        Task<Item?> GetByIdAsync(int id);
        Task AddAsync(Item item);
        Task UpdateAsync(Item item);
        Task DeactivateAsync(int id);
        Task ActivateAsync(int id);
        Task<bool> ExistsAsync(
            string name,
            int brandId,
            string category,
            string kind,
            string size,
            string color,
            int? excludeId = null);
    }
}