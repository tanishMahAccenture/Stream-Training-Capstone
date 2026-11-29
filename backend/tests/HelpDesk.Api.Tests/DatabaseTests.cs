using DataAccess.Models;
using DataAccess.Repository;
using Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace HelpDesk.Api.Tests;

public class DatabaseTests : ApiTestBase
{
    [Fact]
    public async Task Committed_migrations_create_the_schema_and_can_be_applied_again()
    {
        await using HelpDeskDbContext db = Factory.CreateDbContext();
        await db.Database.MigrateAsync();
        Assert.Single(await db.Database.GetAppliedMigrationsAsync());
        Assert.Empty(await db.Database.GetPendingMigrationsAsync());
        Assert.False(db.Database.HasPendingModelChanges());
        Assert.Equal(new[] { "Admin", "User" }, await db.Roles.OrderBy(role => role.RoleId)
            .Select(role => role.RoleName).ToArrayAsync());
        Assert.Equal(new[] { "Open", "Closed" }, await db.Status.OrderBy(status => status.StatusId)
            .Select(status => status.Description).ToArrayAsync());
        Assert.Equal(3, await db.Users.CountAsync());
    }

    [Fact]
    public async Task Demo_initialization_does_not_reset_an_existing_accounts_password_or_role()
    {
        await using HelpDeskDbContext db = Factory.CreateDbContext();
        User user = await db.Users.SingleAsync(user => user.UserName == "employee1");
        var hasher = new PasswordHasher<User>();
        user.PasswordHash = hasher.HashPassword(user, "DifferentPass123!");
        user.RoleId = 1;
        await db.SaveChangesAsync();
        string updatedHash = user.PasswordHash;

        var initializer = new DatabaseInitializer(db, hasher);
        await initializer.InitializeAsync(includeDemoUsers: true);

        Assert.Equal(updatedHash, user.PasswordHash);
        Assert.Equal(1, user.RoleId);
    }

    [Fact]
    public async Task Concurrent_status_changes_cannot_silently_overwrite_each_other()
    {
        await LoginAsync();
        var created = await CreateRequestAsync();
        await using HelpDeskDbContext firstContext = Factory.CreateDbContext();
        await using HelpDeskDbContext secondContext = Factory.CreateDbContext();
        ServiceRequest first = await firstContext.ServiceRequests.SingleAsync(request => request.RequestId == created.RequestId);
        ServiceRequest second = await secondContext.ServiceRequests.SingleAsync(request => request.RequestId == created.RequestId);
        first.ReqStatus = RequestStatus.Closed;
        second.ReqStatus = RequestStatus.Closed;
        await firstContext.SaveChangesAsync();
        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => secondContext.SaveChangesAsync());
    }
}
