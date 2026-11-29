using System.Net.Http.Headers;
using System.Net.Http.Json;
using Services.Dtos;
using Microsoft.AspNetCore.Mvc.Testing;

namespace HelpDesk.Api.Tests;

public abstract class ApiTestBase : IAsyncLifetime
{
    protected const string Api = "/api/ITSRPAPI";
    protected HelpDeskApiFactory Factory { get; } = new();
    protected HttpClient Client { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        await Factory.InitializeDatabaseAsync();
        Client = Factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
    }

    public async Task DisposeAsync()
    {
        Client.Dispose();
        await Factory.DisposeAsync();
    }

    protected async Task<LoginResponse> LoginAsync(string userName = "employee1")
    {
        using HttpResponseMessage response = await Client.PostAsJsonAsync($"{Api}/Authenticate", new
        {
            userName,
            password = userName == "admin" ? HelpDeskApiFactory.AdminPassword : HelpDeskApiFactory.EmployeePassword
        });
        response.EnsureSuccessStatusCode();
        LoginResponse login = (await response.Content.ReadFromJsonAsync<LoginResponse>())!;
        Client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login.AccessToken);
        return login;
    }

    protected async Task<RequestResponse> CreateRequestAsync()
    {
        using HttpResponseMessage response = await Client.PostAsJsonAsync($"{Api}/CreateNewSerRequest", new
        {
            description = "Network access",
            details = "Cannot connect to the office network.",
            justification = "Need access to complete work."
        });
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<RequestResponse>())!;
    }
}
