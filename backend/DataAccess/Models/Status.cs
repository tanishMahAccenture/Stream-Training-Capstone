using System.ComponentModel.DataAnnotations;

namespace DataAccess.Models;

public class Status
{
    [Key]
    public int StatusId { get; set; }

    [Required, StringLength(50)]
    public string Description { get; set; } = string.Empty;
}
