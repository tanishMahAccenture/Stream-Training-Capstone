using System.Net;
using System.Net.Http.Json;
using DataAccess.Repository;
using Services.Dtos;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;

namespace HelpDesk.Api.Tests;

public class StartupTests
{
    [Fact]
    public async Task Fresh_Development_startup_uses_JSON_settings_and_creates_all_demo_accounts()
    {
        await using var factory = new HelpDeskApiFactory
        {
            EnvironmentName = "Development",
            UseAppSettingsJwt = true
        };
        await factory.InitializeDatabaseAsync(includeDemoUsers: false);
        using HttpClient client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost")
        });

        foreach (string userName in new[] { "admin", "employee1", "employee2" })
        {
            string password = HelpDeskApiFactory.EmployeePassword;
            if (userName == "admin") password = HelpDeskApiFactory.AdminPassword;

            using HttpResponseMessage response = await client.PostAsJsonAsync("/api/ITSRPAPI/Authenticate",
                new { userName, password });
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            LoginResponse login = (await response.Content.ReadFromJsonAsync<LoginResponse>())!;
            Assert.Equal(userName, login.User.UserName);
            Assert.NotEmpty(login.AccessToken);
        }

        await using HelpDeskDbContext db = factory.CreateDbContext();
        Assert.Equal(3, await db.Users.CountAsync());
    }

    [Fact]
    public async Task Production_startup_does_not_create_demo_accounts()
    {
        await using var factory = new HelpDeskApiFactory { EnvironmentName = "Production" };
        await factory.InitializeDatabaseAsync(includeDemoUsers: false);
        using HttpClient client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost")
        });
        using HttpResponseMessage response = await client.PostAsJsonAsync("/api/ITSRPAPI/Authenticate", new
        {
            userName = "admin", password = HelpDeskApiFactory.AdminPassword
        });
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        await using HelpDeskDbContext db = factory.CreateDbContext();
        Assert.Empty(await db.Users.ToListAsync());
    }

    [Theory]
    [InlineData("")]
    [InlineData("too-short")]
    public async Task Production_requires_a_valid_separately_configured_signing_key(string key)
    {
        await using var factory = new HelpDeskApiFactory
        {
            EnvironmentName = "Production",
            JwtSigningKey = key
        };
        await factory.InitializeDatabaseAsync(includeDemoUsers: false);
        InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() => factory.CreateClient());
        Assert.Contains("Jwt:SigningKey", exception.Message);
    }
}
