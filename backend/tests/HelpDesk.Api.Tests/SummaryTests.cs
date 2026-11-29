using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Services.Dtos;
using Microsoft.AspNetCore.Mvc.Testing;

namespace HelpDesk.Api.Tests;

public class SummaryTests : ApiTestBase
{
    [Fact]
    public async Task Summary_uses_database_counts_and_only_the_selected_users_requests()
    {
        await LoginAsync();
        RequestResponse first = await CreateRequestAsync();
        await CreateRequestAsync();
        await LoginAsync("employee2");
        await CreateRequestAsync();
        await LoginAsync("admin");
        using HttpResponseMessage closed = await Client.PostAsync($"{Api}/CloseRequest?id={first.RequestId}", null);
        closed.EnsureSuccessStatusCode();

        SummaryResponse summary = (await Client.GetFromJsonAsync<SummaryResponse>($"{Api}/GetSummary?userName=employee1"))!;
        Assert.Equal(2, summary.TotalRequests);
        Assert.Equal(1, summary.OpenRequests);
        Assert.Equal(1, summary.ClosedRequests);
        Assert.Equal(Factory.SummaryProvider.Result.OverallSummary, summary.OverallSummary);
        Assert.Equal(2, Factory.SummaryProvider.LastRequests!.Count);
        Assert.All(Factory.SummaryProvider.LastRequests, request => Assert.Equal("employee1", request.RaisedBy));
    }

    [Fact]
    public async Task An_existing_user_with_no_requests_gets_a_zero_summary_without_an_Agent_call()
    {
        await LoginAsync("admin");
        SummaryResponse summary = (await Client.GetFromJsonAsync<SummaryResponse>($"{Api}/GetSummary?userName=employee1"))!;
        Assert.Equal(0, summary.TotalRequests);
        Assert.Equal(0, summary.OpenRequests);
        Assert.Equal(0, summary.ClosedRequests);
        Assert.Equal("No service requests found.", summary.OverallSummary);
        Assert.Empty(summary.CommonIssues);
        Assert.Null(Factory.SummaryProvider.LastRequests);

        using HttpResponseMessage missing = await Client.GetAsync($"{Api}/GetSummary?userName=missing");
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
    }

    [Theory]
    [InlineData("timeout", HttpStatusCode.GatewayTimeout)]
    [InlineData("upstream", HttpStatusCode.BadGateway)]
    [InlineData("json", HttpStatusCode.BadGateway)]
    [InlineData("empty", HttpStatusCode.BadGateway)]
    public async Task Agent_failures_return_clear_Problem_Details(string failure, HttpStatusCode expected)
    {
        await LoginAsync();
        await CreateRequestAsync();
        await LoginAsync("admin");
        Factory.SummaryProvider.Failure = failure switch
        {
            "timeout" => new OperationCanceledException(),
            "upstream" => new HttpRequestException("Simulated upstream failure"),
            "json" => new JsonException("Simulated malformed JSON"),
            _ => null
        };
        if (failure == "empty") Factory.SummaryProvider.Result = new SummaryNarrative();

        using HttpResponseMessage response = await Client.GetAsync($"{Api}/GetSummary?userName=employee1");
        Assert.Equal(expected, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.Contains("Unable to generate summary", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Missing_Azure_configuration_returns_503_without_breaking_other_endpoints()
    {
        await using var factory = new HelpDeskApiFactory { UseAzureProvider = true };
        await factory.InitializeDatabaseAsync();
        using HttpClient client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost")
        });
        using HttpResponseMessage employeeLogin = await client.PostAsJsonAsync($"{Api}/Authenticate", new
        {
            userName = "employee1", password = HelpDeskApiFactory.EmployeePassword
        });
        var employee = (await employeeLogin.Content.ReadFromJsonAsync<LoginResponse>())!;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", employee.AccessToken);
        using HttpResponseMessage created = await client.PostAsJsonAsync($"{Api}/CreateNewSerRequest", new
        {
            description = "Network", details = "Cannot connect.", justification = "Need access."
        });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);

        using HttpResponseMessage adminLogin = await client.PostAsJsonAsync($"{Api}/Authenticate", new
        {
            userName = "admin", password = HelpDeskApiFactory.AdminPassword
        });
        var admin = (await adminLogin.Content.ReadFromJsonAsync<LoginResponse>())!;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", admin.AccessToken);
        using HttpResponseMessage summary = await client.GetAsync($"{Api}/GetSummary?userName=employee1");
        Assert.Equal(HttpStatusCode.ServiceUnavailable, summary.StatusCode);
        Assert.Contains("configure AzureAi", await summary.Content.ReadAsStringAsync());
    }
}
