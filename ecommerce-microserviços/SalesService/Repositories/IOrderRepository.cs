using SalesService.Models;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace SalesService.Repositories
{
    public interface IOrderRepository
    {
        Task AddAsync(Order order);
        Task<List<Order>> GetAllAsync();
        Task<Order> GetByIdAsync(int id);
        Task SaveChangesAsync();
    }
}
