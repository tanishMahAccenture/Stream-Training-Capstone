using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using DataAccess.Models;
using DataAccess.Repository;
using Services.Dtos;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;

namespace Services;

public class AuthenticationService
{
    private readonly IRepository _repository;
    private readonly IPasswordHasher<User> _passwordHasher;
    private readonly IConfiguration _configuration;

    public AuthenticationService(IRepository repository, IPasswordHasher<User> passwordHasher,
        IConfiguration configuration)
    {
        _repository = repository;
        _passwordHasher = passwordHasher;
        _configuration = configuration;
    }

    public async Task<LoginResponse> AuthenticateAsync(LoginRequest login)
    {
        User? user = await _repository.GetUserAsync(login.UserName.Trim());
        if (user is null)
        {
            throw new ServiceException(401, "Invalid username or password.");
        }

        PasswordVerificationResult result = _passwordHasher.VerifyHashedPassword(user, user.PasswordHash, login.Password);
        if (result == PasswordVerificationResult.Failed)
        {
            throw new ServiceException(401, "Invalid username or password.");
        }

        if (result == PasswordVerificationResult.SuccessRehashNeeded)
        {
            user.PasswordHash = _passwordHasher.HashPassword(user, login.Password);
            await _repository.SaveChangesAsync();
        }

        DateTime now = DateTime.UtcNow;
        DateTime expiresAt = now.AddMinutes(_configuration.GetValue<int>("Jwt:ExpirationMinutes", 60));
        // Claims are the user details that the API can read from a validated token.
        Claim[] claims =
        {
            new(JwtRegisteredClaimNames.Sub, user.UserName),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            new("role", user.Role.RoleName)
        };

        string key = _configuration["Jwt:SigningKey"]!;
        var signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key));
        var token = new JwtSecurityToken(
            issuer: _configuration["Jwt:Issuer"],
            audience: _configuration["Jwt:Audience"],
            claims: claims,
            notBefore: now,
            expires: expiresAt,
            signingCredentials: new SigningCredentials(signingKey, SecurityAlgorithms.HmacSha256));

        return new LoginResponse
        {
            AccessToken = new JwtSecurityTokenHandler().WriteToken(token),
            ExpiresAtUtc = expiresAt,
            User = ToResponse(user)
        };
    }

    public async Task<UserResponse> GetUserAsync(string userName, string currentUserName, bool isAdmin)
    {
        if (!isAdmin && userName != currentUserName)
        {
            throw new ServiceException(403, "You can only view your own account.");
        }

        User? user = await _repository.GetUserAsync(userName);
        if (user is null)
        {
            throw new ServiceException(404, "User not found.");
        }

        return ToResponse(user);
    }

    private static UserResponse ToResponse(User user)
    {
        return new UserResponse
        {
            UserName = user.UserName,
            CreatedOn = user.CreatedOn,
            RoleId = user.RoleId,
            RoleName = user.Role.RoleName
        };
    }
}
