using StockService.Models;

namespace StockService.Repositories
{
    public interface IProductRepository
    {
        Task<IEnumerable<Product>> GetAllAsync();
        Task<Product?> GetByIdAsync(int id);
        Task AddAsync(Product product);
        Task UpdateAsync(Product product); // ✅ adicionado
        Task SaveChangesAsync();
    }
}
