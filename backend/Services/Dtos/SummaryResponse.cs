using System.Text.Json.Serialization;

namespace Services.Dtos;

public class SummaryResponse
{
    public string UserName { get; set; } = string.Empty;
    public int TotalRequests { get; set; }
    public int OpenRequests { get; set; }
    public int ClosedRequests { get; set; }
    public List<string> CommonIssues { get; set; } = new();
    public string OverallSummary { get; set; } = string.Empty;
    public List<string> RecommendedNextActions { get; set; } = new();
}

// The Agent supplies only these narrative fields. Counts always come from the database.
public class SummaryNarrative
{
    [JsonRequired]
    public List<string> CommonIssues { get; set; } = new();
    [JsonRequired]
    public string OverallSummary { get; set; } = string.Empty;
    [JsonRequired]
    public List<string> RecommendedNextActions { get; set; } = new();
}
