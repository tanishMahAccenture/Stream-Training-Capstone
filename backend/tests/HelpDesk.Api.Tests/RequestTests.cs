using System.Net;
using System.Net.Http.Json;
using Services.Dtos;

namespace HelpDesk.Api.Tests;

public class RequestTests : ApiTestBase
{
    [Fact]
    public async Task Employee_can_create_view_reopen_and_delete_a_request_that_an_admin_closes()
    {
        await LoginAsync();
        DateTime startedAt = DateTime.UtcNow;
        using HttpResponseMessage created = await Client.PostAsJsonAsync($"{Api}/CreateNewSerRequest", new
        {
            description = "Network access",
            details = "Cannot connect to the office network.",
            justification = "Need access to complete work.",
            raisedBy = "employee2",
            raisedOn = "2000-01-01T00:00:00Z",
            reqStatus = 2,
            requestId = 9999
        });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        RequestResponse request = (await created.Content.ReadFromJsonAsync<RequestResponse>())!;
        Assert.NotEqual(9999, request.RequestId);
        Assert.Equal("employee1", request.RaisedBy);
        Assert.Equal("Open", request.Status);
        Assert.Equal(1, request.ReqStatus);
        Assert.True(request.RaisedOn >= startedAt);
        Assert.Equal(DateTimeKind.Utc, request.RaisedOn.Kind);

        using HttpResponseMessage detail = await Client.GetAsync(created.Headers.Location);
        Assert.Equal(HttpStatusCode.OK, detail.StatusCode);
        var ownRequests = await Client.GetFromJsonAsync<List<RequestResponse>>($"{Api}/GetRequestByuserName?userName=employee1");
        Assert.Single(ownRequests!);

        await LoginAsync("admin");
        var allRequests = await Client.GetFromJsonAsync<List<RequestResponse>>($"{Api}/GetAllRequest");
        Assert.Single(allRequests!);
        using HttpResponseMessage closed = await Client.PostAsync($"{Api}/CloseRequest?id={request.RequestId}", null);
        Assert.Equal(HttpStatusCode.OK, closed.StatusCode);
        Assert.Equal("Closed", (await closed.Content.ReadFromJsonAsync<RequestResponse>())!.Status);

        await LoginAsync();
        using HttpResponseMessage reopened = await Client.PostAsJsonAsync($"{Api}/reopen", new
        {
            requestId = request.RequestId,
            justification = "Still unable to connect.",
            description = "An attempted unrelated edit"
        });
        Assert.Equal(HttpStatusCode.OK, reopened.StatusCode);
        RequestResponse updated = (await reopened.Content.ReadFromJsonAsync<RequestResponse>())!;
        Assert.Equal("Open", updated.Status);
        Assert.Equal("Still unable to connect.", updated.Justification);
        Assert.Equal(request.Description, updated.Description);
        Assert.Equal(request.RaisedOn, updated.RaisedOn);

        using HttpResponseMessage deleted = await Client.DeleteAsync($"{Api}/Delete?id={request.RequestId}");
        Assert.Equal(HttpStatusCode.OK, deleted.StatusCode);
        using HttpResponseMessage missing = await Client.GetAsync($"{Api}/GetRequestById?reqId={request.RequestId}");
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
    }

    [Fact]
    public async Task An_employee_cannot_read_modify_or_delete_another_employees_request()
    {
        await LoginAsync();
        RequestResponse request = await CreateRequestAsync();
        await LoginAsync("employee2");
        using HttpResponseMessage detail = await Client.GetAsync($"{Api}/GetRequestById?reqId={request.RequestId}");
        using HttpResponseMessage list = await Client.GetAsync($"{Api}/GetRequestByuserName?userName=employee1");
        using HttpResponseMessage delete = await Client.DeleteAsync($"{Api}/Delete?id={request.RequestId}");
        using HttpResponseMessage reopen = await Client.PostAsJsonAsync($"{Api}/reopen", new
        {
            requestId = request.RequestId, justification = "Attempted change"
        });
        Assert.Equal(HttpStatusCode.Forbidden, detail.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, list.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, delete.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, reopen.StatusCode);
        Assert.Empty((await Client.GetFromJsonAsync<List<RequestResponse>>(
            $"{Api}/GetRequestByuserName?userName=employee2"))!);

        await LoginAsync("admin");
        using HttpResponseMessage adminDetail = await Client.GetAsync($"{Api}/GetRequestById?reqId={request.RequestId}");
        Assert.Equal(HttpStatusCode.OK, adminDetail.StatusCode);
        Assert.Single((await Client.GetFromJsonAsync<List<RequestResponse>>(
            $"{Api}/GetRequestByuserName?userName=employee1"))!);
    }

    [Theory]
    [InlineData("employee1", "GET", "GetAllRequest")]
    [InlineData("employee1", "GET", "GetSummary?userName=employee1")]
    [InlineData("employee1", "POST", "CloseRequest?id=1")]
    [InlineData("admin", "POST", "CreateNewSerRequest")]
    [InlineData("admin", "POST", "reopen")]
    [InlineData("admin", "DELETE", "Delete?id=1")]
    public async Task Role_restrictions_are_enforced_before_business_logic(string userName, string method, string action)
    {
        await LoginAsync(userName);
        using var request = new HttpRequestMessage(new HttpMethod(method), $"{Api}/{action}");
        if (method == "POST") request.Content = JsonContent.Create(new { });
        using HttpResponseMessage response = await Client.SendAsync(request);
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Theory]
    [InlineData("description", "")]
    [InlineData("description", "   ")]
    [InlineData("description", null)]
    [InlineData("details", "")]
    [InlineData("justification", "")]
    public async Task Required_request_fields_are_validated(string field, string? value)
    {
        await LoginAsync();
        var input = new Dictionary<string, string?>
        {
            ["description"] = "Network access", ["details"] = "No network.", ["justification"] = "Need access."
        };
        input[field] = value;
        using HttpResponseMessage response = await Client.PostAsJsonAsync($"{Api}/CreateNewSerRequest", input);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Theory]
    [InlineData("description", 51)]
    [InlineData("details", 101)]
    [InlineData("justification", 51)]
    public async Task Request_field_lengths_are_validated(string field, int length)
    {
        await LoginAsync();
        var input = new Dictionary<string, string>
        {
            ["description"] = "Network access", ["details"] = "No network.", ["justification"] = "Need access."
        };
        input[field] = new string('x', length);
        using HttpResponseMessage response = await Client.PostAsJsonAsync($"{Api}/CreateNewSerRequest", input);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Fields_at_their_maximum_lengths_are_accepted()
    {
        await LoginAsync();
        using HttpResponseMessage response = await Client.PostAsJsonAsync($"{Api}/CreateNewSerRequest", new
        {
            description = new string('x', 50), details = new string('x', 100), justification = new string('x', 50)
        });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [Fact]
    public async Task Reopening_requires_a_justification_and_a_closed_request()
    {
        await LoginAsync();
        RequestResponse request = await CreateRequestAsync();
        using HttpResponseMessage open = await Client.PostAsJsonAsync($"{Api}/reopen", new
        {
            requestId = request.RequestId, justification = "Still not working."
        });
        Assert.Equal(HttpStatusCode.Conflict, open.StatusCode);

        await LoginAsync("admin");
        using HttpResponseMessage close = await Client.PostAsync($"{Api}/CloseRequest?id={request.RequestId}", null);
        using HttpResponseMessage closeAgain = await Client.PostAsync($"{Api}/CloseRequest?id={request.RequestId}", null);
        Assert.Equal(HttpStatusCode.OK, close.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, closeAgain.StatusCode);

        await LoginAsync();
        foreach (string? justification in new[] { null, "", "   ", new string('x', 51) })
        {
            using HttpResponseMessage invalid = await Client.PostAsJsonAsync($"{Api}/reopen", new
            {
                requestId = request.RequestId, justification
            });
            Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
        }
    }

    [Fact]
    public async Task Missing_requests_and_empty_lists_follow_the_documented_contract()
    {
        await LoginAsync();
        using HttpResponseMessage get = await Client.GetAsync($"{Api}/GetRequestById?reqId=999");
        using HttpResponseMessage delete = await Client.DeleteAsync($"{Api}/Delete?id=999");
        using HttpResponseMessage reopen = await Client.PostAsJsonAsync($"{Api}/reopen", new
        {
            requestId = 999, justification = "Still not working."
        });
        Assert.Equal(HttpStatusCode.NotFound, get.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, delete.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, reopen.StatusCode);
        Assert.Empty((await Client.GetFromJsonAsync<List<RequestResponse>>(
            $"{Api}/GetRequestByuserName?userName=employee1"))!);

        await LoginAsync("admin");
        using HttpResponseMessage all = await Client.GetAsync($"{Api}/GetAllRequest");
        using HttpResponseMessage close = await Client.PostAsync($"{Api}/CloseRequest?id=999", null);
        Assert.Equal(HttpStatusCode.NotFound, all.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, close.StatusCode);
    }

    [Theory]
    [InlineData("GetRequestById?reqId=0")]
    [InlineData("GetRequestById?reqId=-1")]
    [InlineData("GetRequestByuserName")]
    [InlineData("GetRequestByuserName?userName=%20%20")]
    [InlineData("GetUser?userName=abcdefghijklmnopqrstu")]
    public async Task Invalid_query_parameters_return_400(string action)
    {
        await LoginAsync();
        using HttpResponseMessage response = await Client.GetAsync($"{Api}/{action}");
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Cors_allows_the_configured_frontend_origin()
    {
        using var request = new HttpRequestMessage(HttpMethod.Options, $"{Api}/Authenticate");
        request.Headers.Add("Origin", "http://localhost:5173");
        request.Headers.Add("Access-Control-Request-Method", "POST");
        request.Headers.Add("Access-Control-Request-Headers", "content-type");
        using HttpResponseMessage response = await Client.SendAsync(request);
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal("http://localhost:5173", response.Headers.GetValues("Access-Control-Allow-Origin").Single());
    }
}
