using DataAccess.Models;
using DataAccess.Repository;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Services;

public class DatabaseInitializer
{
    private readonly HelpDeskDbContext _dbContext;
    private readonly IPasswordHasher<User> _passwordHasher;

    public DatabaseInitializer(HelpDeskDbContext dbContext, IPasswordHasher<User> passwordHasher)
    {
        _dbContext = dbContext;
        _passwordHasher = passwordHasher;
    }

    public async Task InitializeAsync(bool includeDemoUsers)
    {
        if ((await _dbContext.Database.GetPendingMigrationsAsync()).Any())
        {
            throw new InvalidOperationException(
                "Database setup is incomplete. Apply the committed EF migrations using the README setup command.");
        }

        if (includeDemoUsers)
        {
            // These accounts are for the local capstone demo. Program.cs enables them only in Development.
            await AddDemoUserAsync("admin", "AdminPass123!", RoleNames.Admin);
            await AddDemoUserAsync("employee1", "EmployeePass123!", RoleNames.User);
            await AddDemoUserAsync("employee2", "EmployeePass123!", RoleNames.User);
        }
    }

    private async Task AddDemoUserAsync(string userName, string password, string roleName)
    {
        if (await _dbContext.Users.AnyAsync(user => user.UserName == userName))
        {
            return; // Keep existing passwords and roles when the application restarts.
        }

        Role role = await _dbContext.Roles.SingleAsync(role => role.RoleName == roleName);
        var user = new User
        {
            UserName = userName,
            RoleId = role.RoleId,
            CreatedOn = DateTime.UtcNow
        };

        // The database stores a hash, never the demo password itself.
        user.PasswordHash = _passwordHasher.HashPassword(user, password);
        _dbContext.Users.Add(user);
        await _dbContext.SaveChangesAsync();
    }
}
