using DataAccess.Models;
using Microsoft.EntityFrameworkCore;

namespace DataAccess.Repository;

public class Repository : IRepository
{
    private readonly HelpDeskDbContext _dbContext;

    public Repository(HelpDeskDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<User?> GetUserAsync(string userName)
    {
        return _dbContext.Users.Include(user => user.Role)
            .SingleOrDefaultAsync(user => user.UserName == userName);
    }

    public Task<List<ServiceRequest>> ViewRequestsAsync(string? userName)
    {
        IQueryable<ServiceRequest> query = _dbContext.ServiceRequests.AsNoTracking();
        if (userName is not null)
        {
            query = query.Where(request => request.RaisedBy == userName);
        }

        return query.OrderByDescending(request => request.RequestId).ToListAsync();
    }

    public Task<ServiceRequest?> GetRequestByIdAsync(int requestId)
    {
        return _dbContext.ServiceRequests
            .SingleOrDefaultAsync(request => request.RequestId == requestId);
    }

    public async Task RaiseRequestAsync(ServiceRequest request)
    {
        _dbContext.ServiceRequests.Add(request);
        await _dbContext.SaveChangesAsync();
    }

    public async Task DeleteRequestAsync(ServiceRequest request)
    {
        _dbContext.ServiceRequests.Remove(request);
        await _dbContext.SaveChangesAsync();
    }

    public async Task SaveChangesAsync()
    {
        await _dbContext.SaveChangesAsync();
    }
}
