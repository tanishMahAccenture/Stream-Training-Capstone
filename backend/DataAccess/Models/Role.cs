using System.ComponentModel.DataAnnotations;

namespace DataAccess.Models;

public class Role
{
    [Key]
    public int RoleId { get; set; }

    [Required, StringLength(35)]
    public string RoleName { get; set; } = string.Empty;
}
