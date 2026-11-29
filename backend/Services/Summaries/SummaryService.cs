using DataAccess.Models;
using DataAccess.Repository;
using Services.Dtos;
using Microsoft.Extensions.Logging;

namespace Services.Summaries;

public class SummaryService
{
    private readonly IRepository _repository;
    private readonly IAgentSummaryProvider _provider;
    private readonly ILogger<SummaryService> _logger;

    public SummaryService(IRepository repository, IAgentSummaryProvider provider, ILogger<SummaryService> logger)
    {
        _repository = repository;
        _provider = provider;
        _logger = logger;
    }

    public async Task<SummaryResponse> GetSummaryAsync(string userName, CancellationToken cancellationToken)
    {
        if (await _repository.GetUserAsync(userName) is null)
        {
            throw new ServiceException(404, "User not found.");
        }

        List<ServiceRequest> requests = await _repository.ViewRequestsAsync(userName);
        var summary = new SummaryResponse
        {
            UserName = userName,
            TotalRequests = requests.Count,
            OpenRequests = requests.Count(request => request.ReqStatus == RequestStatus.Open),
            ClosedRequests = requests.Count(request => request.ReqStatus == RequestStatus.Closed)
        };

        if (requests.Count == 0)
        {
            summary.OverallSummary = "No service requests found.";
            return summary;
        }

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(60));
        try
        {
            SummaryNarrative narrative = await _provider.GenerateAsync(requests, timeout.Token);
            if (narrative is null || narrative.CommonIssues is null || narrative.RecommendedNextActions is null
                || string.IsNullOrWhiteSpace(narrative.OverallSummary)
                || narrative.CommonIssues.Any(string.IsNullOrWhiteSpace)
                || narrative.RecommendedNextActions.Any(string.IsNullOrWhiteSpace))
            {
                throw new ServiceException(502, "Unable to generate summary: the Azure Agent returned an invalid summary.");
            }

            summary.CommonIssues = narrative.CommonIssues;
            summary.OverallSummary = narrative.OverallSummary;
            summary.RecommendedNextActions = narrative.RecommendedNextActions;
            return summary;
        }
        catch (ServiceException)
        {
            throw;
        }
        catch (OperationCanceledException)
        {
            if (cancellationToken.IsCancellationRequested)
            {
                throw;
            }

            throw new ServiceException(504, "Unable to generate summary: the Azure Agent request timed out.");
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Azure Agent summary generation failed.");
            throw new ServiceException(502, "Unable to generate summary: the Azure Agent call failed or returned invalid JSON.");
        }
    }
}
