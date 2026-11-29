using DataAccess.Models;
using DataAccess.Repository;
using Services.Dtos;

namespace Services;

public class RequestService
{
    private readonly IRepository _repository;

    public RequestService(IRepository repository)
    {
        _repository = repository;
    }

    public async Task<List<RequestResponse>> GetAllAsync()
    {
        List<ServiceRequest> requests = await _repository.ViewRequestsAsync(null);
        if (requests.Count == 0)
        {
            throw new ServiceException(404, "No service requests found.");
        }

        return requests.Select(ToResponse).ToList();
    }

    public async Task<List<RequestResponse>> GetByUserAsync(string userName, string currentUserName, bool isAdmin)
    {
        if (!isAdmin && userName != currentUserName)
        {
            throw new ServiceException(403, "You can only view your own requests.");
        }

        List<ServiceRequest> requests = await _repository.ViewRequestsAsync(userName);
        return requests.Select(ToResponse).ToList();
    }

    public async Task<RequestResponse> GetByIdAsync(int requestId, string currentUserName, bool isAdmin)
    {
        ServiceRequest request = await FindRequestAsync(requestId);
        CheckOwnership(request, currentUserName, isAdmin);
        return ToResponse(request);
    }

    public async Task<RequestResponse> CreateAsync(CreateRequest input, string currentUserName)
    {
        var request = new ServiceRequest
        {
            Description = input.Description.Trim(),
            Details = input.Details.Trim(),
            Justification = input.Justification.Trim(),
            RaisedBy = currentUserName,
            RaisedOn = DateTime.UtcNow,
            ReqStatus = RequestStatus.Open
        };

        await _repository.RaiseRequestAsync(request);
        return ToResponse(request);
    }

    public async Task<RequestResponse> ReopenAsync(ReopenRequest input, string currentUserName)
    {
        ServiceRequest request = await FindRequestAsync(input.RequestId);
        CheckOwnership(request, currentUserName, isAdmin: false);
        if (request.ReqStatus != RequestStatus.Closed)
        {
            throw new ServiceException(409, "Only a closed request can be reopened.");
        }

        request.Justification = input.Justification.Trim();
        request.ReqStatus = RequestStatus.Open;
        await _repository.SaveChangesAsync();
        return ToResponse(request);
    }

    public async Task<RequestResponse> CloseAsync(int requestId)
    {
        ServiceRequest request = await FindRequestAsync(requestId);
        if (request.ReqStatus != RequestStatus.Open)
        {
            throw new ServiceException(409, "Only an open request can be closed.");
        }

        request.ReqStatus = RequestStatus.Closed;
        await _repository.SaveChangesAsync();
        return ToResponse(request);
    }

    public async Task DeleteAsync(int requestId, string currentUserName)
    {
        ServiceRequest request = await FindRequestAsync(requestId);
        CheckOwnership(request, currentUserName, isAdmin: false);
        await _repository.DeleteRequestAsync(request);
    }

    private async Task<ServiceRequest> FindRequestAsync(int requestId)
    {
        ServiceRequest? request = await _repository.GetRequestByIdAsync(requestId);
        if (request is null)
        {
            throw new ServiceException(404, "Service request not found.");
        }

        return request;
    }

    private static void CheckOwnership(ServiceRequest request, string userName, bool isAdmin)
    {
        // Knowing a request ID does not give an employee permission to access someone else's request.
        if (!isAdmin && request.RaisedBy != userName)
        {
            throw new ServiceException(403, "You can only access your own requests.");
        }
    }

    private static RequestResponse ToResponse(ServiceRequest request)
    {
        return new RequestResponse
        {
            RequestId = request.RequestId,
            Description = request.Description,
            Details = request.Details,
            RaisedBy = request.RaisedBy,
            RaisedOn = request.RaisedOn,
            Justification = request.Justification,
            ReqStatus = request.ReqStatus,
            Status = request.ReqStatus == RequestStatus.Open ? "Open" : "Closed"
        };
    }
}
