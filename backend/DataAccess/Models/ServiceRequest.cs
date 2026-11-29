using System.ComponentModel.DataAnnotations;

namespace DataAccess.Models;

public class ServiceRequest
{
    [Key]
    public int RequestId { get; set; }

    [Required, StringLength(50)]
    public string Description { get; set; } = string.Empty;

    [Required, StringLength(100)]
    public string Details { get; set; } = string.Empty;

    [Required, StringLength(20)]
    public string RaisedBy { get; set; } = string.Empty;
    public User RaisedByUser { get; set; } = null!;

    public DateTime RaisedOn { get; set; } = DateTime.UtcNow;

    [Required, StringLength(50)]
    public string Justification { get; set; } = string.Empty;

    // EF checks the original status when saving, preventing simultaneous conflicting changes.
    [ConcurrencyCheck]
    public int ReqStatus { get; set; }
    public Status Status { get; set; } = null!;
}
