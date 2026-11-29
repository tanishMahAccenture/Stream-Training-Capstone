using System.ComponentModel.DataAnnotations;

namespace Services.Dtos;

public class CreateRequest
{
    [Required, StringLength(50)]
    public string Description { get; set; } = string.Empty;

    [Required, StringLength(100)]
    public string Details { get; set; } = string.Empty;

    [Required, StringLength(50)]
    public string Justification { get; set; } = string.Empty;
}

public class ReopenRequest
{
    [Range(1, int.MaxValue)]
    public int RequestId { get; set; }

    [Required, StringLength(50)]
    public string Justification { get; set; } = string.Empty;
}

public class RequestResponse
{
    public int RequestId { get; set; }
    public string Description { get; set; } = string.Empty;
    public string Details { get; set; } = string.Empty;
    public string RaisedBy { get; set; } = string.Empty;
    public DateTime RaisedOn { get; set; }
    public string Justification { get; set; } = string.Empty;
    public int ReqStatus { get; set; }
    public string Status { get; set; } = string.Empty;
}
