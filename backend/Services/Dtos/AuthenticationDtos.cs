using System.ComponentModel.DataAnnotations;

namespace Services.Dtos;

public class LoginRequest
{
    [Required, StringLength(20)]
    public string UserName { get; set; } = string.Empty;

    [Required, StringLength(20, MinimumLength = 8)]
    public string Password { get; set; } = string.Empty;
}

public class UserResponse
{
    public string UserName { get; set; } = string.Empty;
    public DateTime CreatedOn { get; set; }
    public int RoleId { get; set; }
    public string RoleName { get; set; } = string.Empty;
}

public class LoginResponse
{
    public string AccessToken { get; set; } = string.Empty;
    public DateTime ExpiresAtUtc { get; set; }
    public UserResponse User { get; set; } = new();
}
