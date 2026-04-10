using Microsoft.AspNetCore.Mvc;
using TaskManagerAPI.Data;
using TaskManagerAPI.DTOs;
using TaskManagerAPI.Models;
using TaskManagerAPI.Services;

namespace TaskManagerAPI.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly AuthService _auth;

    public AuthController(AppDbContext context, AuthService auth)
    {
        _context = context;
        _auth = auth;
    }

    [HttpPost("register")]
    public IActionResult Register(RegisterDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Name) || string.IsNullOrWhiteSpace(dto.Email) || string.IsNullOrWhiteSpace(dto.Password))
        {
            return BadRequest(new { message = "Name, email and password are required." });
        }

        if (_context.Users.Any(x => x.Email == dto.Email))
        {
            return BadRequest(new { message = "Email already exists." });
        }

        var user = new User
        {
            Name = dto.Name,
            Email = dto.Email,
            Password = string.Empty
        };

        user.Password = _auth.HashPassword(user, dto.Password);

        _context.Users.Add(user);
        _context.SaveChanges();

        var token = _auth.GenerateToken(user);

        return Ok(new
        {
            token,
            name = user.Name,
            email = user.Email
        });
    }

    [HttpPost("login")]
    public IActionResult Login(LoginDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Email) || string.IsNullOrWhiteSpace(dto.Password))
        {
            return BadRequest(new { message = "Email and password are required." });
        }

        var user = _context.Users.FirstOrDefault(x => x.Email == dto.Email);

        if (user is null)
        {
            return Unauthorized(new { message = "Invalid email or password." });
        }

        if (!_auth.VerifyPassword(user, dto.Password))
        {
            return Unauthorized(new { message = "Invalid email or password." });
        }

        _auth.UpgradeLegacyPassword(user, dto.Password);
        _context.SaveChanges();

        var token = _auth.GenerateToken(user);

        return Ok(new
        {
            token,
            name = user.Name,
            email = user.Email
        });
    }
}
