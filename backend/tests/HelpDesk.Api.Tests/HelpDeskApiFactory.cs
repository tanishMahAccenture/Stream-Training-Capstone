using backend;
using DataAccess.Models;
using DataAccess.Repository;
using Services;
using Services.Dtos;
using Services.Summaries;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;

namespace HelpDesk.Api.Tests;

public class HelpDeskApiFactory : WebApplicationFactory<Program>
{
    public const string SigningKey = "integration-tests-only-signing-key-at-least-32-bytes";
    public const string EmployeePassword = "EmployeePass123!";
    public const string AdminPassword = "AdminPass123!";

    public string DatabasePath { get; } = Path.Combine(Path.GetTempPath(), $"helpdesk-test-{Guid.NewGuid():N}.db");
    public FakeSummaryProvider SummaryProvider { get; } = new();
    public bool UseAzureProvider { get; set; }
    public string EnvironmentName { get; set; } = "Testing";
    public bool UseAppSettingsJwt { get; set; }
    public string JwtSigningKey { get; set; } = SigningKey;

    private string ConnectionString => new SqliteConnectionStringBuilder
    {
        DataSource = DatabasePath,
        Pooling = false
    }.ToString();

    public HelpDeskDbContext CreateDbContext()
    {
        return new HelpDeskDbContext(new DbContextOptionsBuilder<HelpDeskDbContext>()
            .UseSqlite(ConnectionString).Options);
    }

    public async Task InitializeDatabaseAsync(bool includeDemoUsers = true)
    {
        await using HelpDeskDbContext db = CreateDbContext();
        await db.Database.MigrateAsync();
        var initializer = new DatabaseInitializer(db, new PasswordHasher<User>());
        await initializer.InitializeAsync(includeDemoUsers);
        await initializer.InitializeAsync(includeDemoUsers);
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment(EnvironmentName);
        builder.ConfigureAppConfiguration((_, configuration) =>
        {
            var settings = new Dictionary<string, string?>
            {
                ["AzureAi:ProjectEndpoint"] = "",
                ["AzureAi:AgentId"] = ""
            };
            if (!UseAppSettingsJwt)
            {
                settings["Jwt:Issuer"] = "ITSRPAPI";
                settings["Jwt:Audience"] = "ITSRPClient";
                settings["Jwt:SigningKey"] = JwtSigningKey;
                settings["Jwt:ExpirationMinutes"] = "60";
            }

            configuration.AddInMemoryCollection(settings);
        });

        builder.ConfigureServices(services =>
        {
            services.RemoveAll<HelpDeskDbContext>();
            services.RemoveAll<DbContextOptions<HelpDeskDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<HelpDeskDbContext>>();
            services.AddDbContext<HelpDeskDbContext>(options => options.UseSqlite(ConnectionString));

            if (!UseAzureProvider)
            {
                services.RemoveAll<IAgentSummaryProvider>();
                services.AddSingleton<IAgentSummaryProvider>(SummaryProvider);
            }
        });
        builder.ConfigureLogging(logging => logging.ClearProviders());
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        foreach (string suffix in new[] { "", "-shm", "-wal" })
        {
            File.Delete(DatabasePath + suffix);
        }
    }
}

public class FakeSummaryProvider : IAgentSummaryProvider
{
    public Exception? Failure { get; set; }
    public SummaryNarrative Result { get; set; } = new()
    {
        CommonIssues = new List<string> { "Network connectivity" },
        OverallSummary = "The user needs help with network access.",
        RecommendedNextActions = new List<string> { "Check the network connection." }
    };
    public IReadOnlyList<ServiceRequest>? LastRequests { get; private set; }

    public Task<SummaryNarrative> GenerateAsync(IReadOnlyList<ServiceRequest> requests, CancellationToken cancellationToken)
    {
        LastRequests = requests;
        return Failure is null ? Task.FromResult(Result) : Task.FromException<SummaryNarrative>(Failure);
    }
}
