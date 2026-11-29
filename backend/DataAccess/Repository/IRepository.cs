using DataAccess.Models;

namespace DataAccess.Repository;

public interface IRepository
{
    Task<User?> GetUserAsync(string userName);
    Task<List<ServiceRequest>> ViewRequestsAsync(string? userName);
    Task<ServiceRequest?> GetRequestByIdAsync(int requestId);
    Task RaiseRequestAsync(ServiceRequest request);
    Task DeleteRequestAsync(ServiceRequest request);
    Task SaveChangesAsync();
}
