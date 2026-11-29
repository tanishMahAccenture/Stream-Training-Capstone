using System.ComponentModel.DataAnnotations;

namespace DataAccess.Models;

public class User
{
    [Key, StringLength(20)]
    public string UserName { get; set; } = string.Empty;

    // A password hash is longer than the original password and is never returned by the API.
    [Required]
    public string PasswordHash { get; set; } = string.Empty;

    public DateTime CreatedOn { get; set; } = DateTime.UtcNow;

    public int RoleId { get; set; }
    public Role Role { get; set; } = null!;
}
