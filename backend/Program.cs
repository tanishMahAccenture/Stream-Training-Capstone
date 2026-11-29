
using System.Text;
using DataAccess.Models;
using DataAccess.Repository;
using Services;
using Services.Summaries;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;

namespace backend;

public class Program
{
    public static async Task Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);

        builder.Services.AddControllers();
        builder.Services.AddProblemDetails();

        // Relative paths are resolved from the API project, not from a particular developer's machine.
        string databasePath = builder.Configuration["Database:Path"] ?? "Database/helpdesk.db";
        databasePath = Path.GetFullPath(databasePath, builder.Environment.ContentRootPath);
        Directory.CreateDirectory(Path.GetDirectoryName(databasePath)!);
        string connectionString = new SqliteConnectionStringBuilder { DataSource = databasePath }.ToString();
        builder.Services.AddDbContext<HelpDeskDbContext>(options => options.UseSqlite(connectionString));

        builder.Services.AddScoped<IRepository, Repository>();
        builder.Services.AddScoped<IPasswordHasher<User>, PasswordHasher<User>>();
        builder.Services.AddScoped<AuthenticationService>();
        builder.Services.AddScoped<RequestService>();
        builder.Services.AddScoped<SummaryService>();
        builder.Services.AddScoped<DatabaseInitializer>();
        builder.Services.AddSingleton<IAgentSummaryProvider, AzureAgentSummaryProvider>();

        // Read JWT settings from appsettings.json and appsettings.Development.json.
        builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                string key = builder.Configuration["Jwt:SigningKey"]!;
                options.MapInboundClaims = false;
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = builder.Configuration["Jwt:Issuer"],
                    ValidateAudience = true,
                    ValidAudience = builder.Configuration["Jwt:Audience"],
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)),
                    ValidAlgorithms = new[] { SecurityAlgorithms.HmacSha256 },
                    NameClaimType = "sub",
                    RoleClaimType = "role",
                    ClockSkew = TimeSpan.FromSeconds(30)
                };
                options.Events = new JwtBearerEvents
                {
                    OnTokenValidated = context =>
                    {
                        if (string.IsNullOrWhiteSpace(context.Principal?.FindFirst("sub")?.Value)
                            || !(context.Principal.IsInRole(RoleNames.Admin) || context.Principal.IsInRole(RoleNames.User)))
                        {
                            context.Fail("The token must identify a user and a supported role.");
                        }

                        return Task.CompletedTask;
                    }
                };
            });

        builder.Services.AddAuthorization(options =>
            options.FallbackPolicy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

        string[] allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
            ?? new[] { "http://localhost:5173" };
        builder.Services.AddCors(options => options.AddPolicy("Frontend", policy =>
            policy.WithOrigins(allowedOrigins).AllowAnyHeader().AllowAnyMethod()));

        builder.Services.AddEndpointsApiExplorer();
        builder.Services.AddSwaggerGen(options =>
        {
            options.SwaggerDoc("v1", new OpenApiInfo { Title = "IT Service Desk API", Version = "v1" });
            options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
            {
                Type = SecuritySchemeType.Http,
                Scheme = "bearer",
                BearerFormat = "JWT",
                Description = "Log in with Authenticate, then paste the returned accessToken here."
            });
            options.AddSecurityRequirement(new OpenApiSecurityRequirement
            {
                [new OpenApiSecurityScheme
                {
                    Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
                }] = Array.Empty<string>()
            });
        });

        var app = builder.Build();

        string signingKey = app.Configuration["Jwt:SigningKey"] ?? string.Empty;
        if (string.IsNullOrWhiteSpace(signingKey) || Encoding.UTF8.GetByteCount(signingKey) < 32)
        {
            throw new InvalidOperationException(
                "Set Jwt:SigningKey to at least 32 bytes in appsettings.json. "
                + "For the local demo, use the Development environment to load the included demo key.");
        }

        if (string.IsNullOrWhiteSpace(app.Configuration["Jwt:Issuer"])
            || string.IsNullOrWhiteSpace(app.Configuration["Jwt:Audience"]))
        {
            throw new InvalidOperationException("Set Jwt:Issuer and Jwt:Audience in appsettings.json.");
        }

        int expirationMinutes = app.Configuration.GetValue<int>("Jwt:ExpirationMinutes", 60);
        if (expirationMinutes < 1 || expirationMinutes > 1440)
        {
            throw new InvalidOperationException("Jwt:ExpirationMinutes must be between 1 and 1440.");
        }

        // Apply migrations using the README command. Startup adds demo accounts only in Development.
        using (IServiceScope scope = app.Services.CreateScope())
        {
            DatabaseInitializer initializer = scope.ServiceProvider.GetRequiredService<DatabaseInitializer>();
            await initializer.InitializeAsync(includeDemoUsers: app.Environment.IsDevelopment());
        }

        app.UseMiddleware<ExceptionHandlingMiddleware>();
        app.UseStatusCodePages(async context =>
        {
            await Results.Problem(statusCode: context.HttpContext.Response.StatusCode).ExecuteAsync(context.HttpContext);
        });

        if (app.Environment.IsDevelopment())
        {
            app.UseSwagger();
            app.UseSwaggerUI();
        }

        app.UseHttpsRedirection();
        app.UseCors("Frontend");
        app.UseAuthentication();
        app.UseAuthorization();
        app.MapControllers();
        await app.RunAsync();
    }
}
