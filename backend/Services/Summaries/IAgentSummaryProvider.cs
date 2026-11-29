using DataAccess.Models;
using Services.Dtos;

namespace Services.Summaries;

public interface IAgentSummaryProvider
{
    Task<SummaryNarrative> GenerateAsync(IReadOnlyList<ServiceRequest> requests, CancellationToken cancellationToken);
}
