using DataAccess.Models;
using Microsoft.EntityFrameworkCore;

namespace DataAccess.Repository;

public class HelpDeskDbContext : DbContext
{
    public HelpDeskDbContext(DbContextOptions<HelpDeskDbContext> options) : base(options)
    {
    }

    public DbSet<Role> Roles => Set<Role>();
    public DbSet<User> Users => Set<User>();
    public DbSet<Status> Status => Set<Status>();
    public DbSet<ServiceRequest> ServiceRequests => Set<ServiceRequest>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Role>().HasIndex(role => role.RoleName).IsUnique();
        modelBuilder.Entity<Role>().HasData(
            new Role { RoleId = 1, RoleName = RoleNames.Admin },
            new Role { RoleId = 2, RoleName = RoleNames.User });

        modelBuilder.Entity<Status>().HasData(
            new Status { StatusId = RequestStatus.Open, Description = "Open" },
            new Status { StatusId = RequestStatus.Closed, Description = "Closed" });

        modelBuilder.Entity<User>()
            .HasOne(user => user.Role).WithMany().HasForeignKey(user => user.RoleId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<ServiceRequest>()
            .HasOne(request => request.RaisedByUser).WithMany().HasForeignKey(request => request.RaisedBy)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<ServiceRequest>()
            .HasOne(request => request.Status).WithMany().HasForeignKey(request => request.ReqStatus)
            .OnDelete(DeleteBehavior.Restrict);

        // SQLite stores DateTime without its Kind. Restore UTC when reading it back.
        modelBuilder.Entity<User>().Property(user => user.CreatedOn)
            .HasConversion(value => value, value => DateTime.SpecifyKind(value, DateTimeKind.Utc));
        modelBuilder.Entity<ServiceRequest>().Property(request => request.RaisedOn)
            .HasConversion(value => value, value => DateTime.SpecifyKind(value, DateTimeKind.Utc));
    }
}
