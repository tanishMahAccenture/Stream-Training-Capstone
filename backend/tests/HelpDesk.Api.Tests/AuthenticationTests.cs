using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using DataAccess.Models;
using DataAccess.Repository;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

namespace HelpDesk.Api.Tests;

public class AuthenticationTests : ApiTestBase
{
    [Fact]
    public async Task Login_returns_a_JWT_and_safe_user_details_and_stores_only_a_hash()
    {
        var login = await LoginAsync();
        Assert.Equal("employee1", login.User.UserName);
        Assert.Equal("User", login.User.RoleName);
        Assert.True(login.ExpiresAtUtc > DateTime.UtcNow);
        Assert.Equal(DateTimeKind.Utc, login.User.CreatedOn.Kind);

        var token = new JwtSecurityTokenHandler().ReadJwtToken(login.AccessToken);
        Assert.Equal("employee1", token.Subject);
        Assert.Contains(token.Claims, claim => claim.Type == "role" && claim.Value == "User");

        using HttpResponseMessage response = await Client.GetAsync($"{Api}/GetUser?userName=employee1");
        Assert.DoesNotContain("password", (await response.Content.ReadAsStringAsync()).ToLowerInvariant());

        await using HelpDeskDbContext db = Factory.CreateDbContext();
        User user = await db.Users.SingleAsync(user => user.UserName == "employee1");
        Assert.NotEqual(HelpDeskApiFactory.EmployeePassword, user.PasswordHash);
        Assert.NotEqual(PasswordVerificationResult.Failed,
            new PasswordHasher<User>().VerifyHashedPassword(user, user.PasswordHash, HelpDeskApiFactory.EmployeePassword));
        Assert.Equal(3, await db.Users.CountAsync());
    }

    [Theory]
    [InlineData("employee1", "IncorrectPass123!")]
    [InlineData("missing", "IncorrectPass123!")]
    public async Task Invalid_credentials_return_401(string userName, string password)
    {
        using HttpResponseMessage response = await Client.PostAsJsonAsync($"{Api}/Authenticate", new { userName, password });
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.True(response.Headers.CacheControl?.NoStore);
    }

    [Theory]
    [InlineData("", "EmployeePass123!")]
    [InlineData("employee1", "short")]
    [InlineData("employee1", "password-longer-than-twenty")]
    public async Task Invalid_login_fields_return_400(string userName, string password)
    {
        using HttpResponseMessage response = await Client.PostAsJsonAsync($"{Api}/Authenticate", new { userName, password });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Theory]
    [InlineData("GET", "GetAllRequest")]
    [InlineData("GET", "GetRequestByuserName?userName=employee1")]
    [InlineData("GET", "GetRequestById?reqId=1")]
    [InlineData("GET", "GetUser?userName=employee1")]
    [InlineData("GET", "GetSummary?userName=employee1")]
    [InlineData("POST", "CreateNewSerRequest")]
    [InlineData("POST", "reopen")]
    [InlineData("POST", "CloseRequest?id=1")]
    [InlineData("DELETE", "Delete?id=1")]
    public async Task Every_business_endpoint_requires_authentication(string method, string action)
    {
        using var request = new HttpRequestMessage(new HttpMethod(method), $"{Api}/{action}");
        if (method == "POST") request.Content = JsonContent.Create(new { });
        using HttpResponseMessage response = await Client.SendAsync(request);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [InlineData("expired")]
    [InlineData("tampered")]
    [InlineData("issuer")]
    [InlineData("audience")]
    [InlineData("key")]
    [InlineData("subject")]
    [InlineData("role")]
    public async Task Invalid_tokens_are_rejected(string invalidPart)
    {
        DateTime expires = invalidPart == "expired" ? DateTime.UtcNow.AddHours(-1) : DateTime.UtcNow.AddHours(1);
        string key = invalidPart == "key" ? new string('x', 64) : HelpDeskApiFactory.SigningKey;
        var token = new JwtSecurityToken(
            issuer: invalidPart == "issuer" ? "wrong" : "ITSRPAPI",
            audience: invalidPart == "audience" ? "wrong" : "ITSRPClient",
            claims: new[]
            {
                new Claim("sub", invalidPart == "subject" ? "" : "employee1"),
                new Claim("role", invalidPart == "role" ? "Unknown" : "User")
            },
            notBefore: DateTime.UtcNow.AddHours(-2), expires: expires,
            signingCredentials: new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)),
                SecurityAlgorithms.HmacSha256));
        string encoded = new JwtSecurityTokenHandler().WriteToken(token);
        if (invalidPart == "tampered")
        {
            string[] parts = encoded.Split('.');
            parts[2] = (parts[2][0] == 'A' ? "B" : "A") + parts[2][1..];
            encoded = string.Join('.', parts);
        }

        Client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", encoded);
        using HttpResponseMessage response = await Client.GetAsync($"{Api}/GetUser?userName=employee1");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Employees_can_only_view_their_account_and_admins_can_view_other_accounts()
    {
        await LoginAsync();
        using HttpResponseMessage forbidden = await Client.GetAsync($"{Api}/GetUser?userName=employee2");
        Assert.Equal(HttpStatusCode.Forbidden, forbidden.StatusCode);
        await LoginAsync("admin");
        using HttpResponseMessage allowed = await Client.GetAsync($"{Api}/GetUser?userName=employee2");
        Assert.Equal(HttpStatusCode.OK, allowed.StatusCode);
        using HttpResponseMessage missing = await Client.GetAsync($"{Api}/GetUser?userName=missing");
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
    }
}
