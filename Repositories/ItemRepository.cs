using JelycoWarehouse.Interfaces;
using JelycoWarehouse.Models;
using Microsoft.EntityFrameworkCore;

namespace JelycoWarehouse.Repositories
{
    public class ItemRepository : IItemRepository
    {
        private readonly WarehouseContext _context;

        public ItemRepository(WarehouseContext context)
        {
            _context = context;
        }

        public async Task<IEnumerable<Item>> GetAllAsync()
        {
            return await _context.Items
                .AsNoTracking()
                .Include(i => i.Brand)
                .OrderBy(i => i.Name)
                .ToListAsync();
        }

        public async Task<int> CountActiveAsync()
        {
            return await _context.Items.CountAsync(i => i.IsActive);
        }

        public async Task<bool> BrandExistsAsync(int brandId)
        {
            return await _context.Brands
                .AnyAsync(b => b.Id == brandId && b.IsActive);
        }

        public async Task<Item?> GetByIdAsync(int id)
        {
            return await _context.Items
                .Include(i => i.Brand)
                .FirstOrDefaultAsync(i => i.Id == id);
        }

        public async Task AddAsync(Item item)
        {
            _context.Items.Add(item);
            await _context.SaveChangesAsync();
        }

        public async Task UpdateAsync(Item item)
        {
            _context.Items.Update(item);
            await _context.SaveChangesAsync();
        }

        public async Task ActivateAsync(int id)
        {
            var item = await _context.Items.FindAsync(id);

            if (item == null)
                throw new KeyNotFoundException("Item not found.");

            item.IsActive = true;

            await _context.SaveChangesAsync();
        }

        public async Task DeactivateAsync(int id)
        {
            var item = await _context.Items.FindAsync(id);

            if (item == null)
                throw new KeyNotFoundException("Item not found.");

            item.IsActive = false;

            await _context.SaveChangesAsync();
        }

        public async Task<bool> ExistsAsync(
            string name,
            int brandId,
            string category,
            string kind,
            string size,
            string color,
            int? excludeId = null)
        {
            var query = _context.Items.AsQueryable();

            if (excludeId.HasValue)
            {
                query = query.Where(i => i.Id != excludeId.Value);
            }

            return await query.AnyAsync(i =>
                i.Name.ToLower() == name.ToLower() &&
                i.BrandId == brandId &&
                i.Category.ToLower() == category.ToLower() &&
                i.Kind.ToLower() == kind.ToLower() &&
                i.Size.ToLower() == size.ToLower() &&
                i.Color.ToLower() == color.ToLower()
            );
        }
    }
}