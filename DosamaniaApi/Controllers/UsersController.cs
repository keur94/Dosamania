using DosamaniaApi.Data;
using DosamaniaApi.DTOs;
using DosamaniaApi.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DosamaniaApi.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "SuperAdmin")]
public class UsersController : ControllerBase
{
    private readonly DosamaniaDbContext _context;

    public UsersController(DosamaniaDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<UserDetailDto>>> GetUsers()
    {
        var users = await _context.Users
            .OrderBy(u => u.Id)
            .Select(u => new UserDetailDto
            {
                Id = u.Id,
                Username = u.Username,
                Password = u.Password,
                Role = u.Role,
                IsActive = u.IsActive,
                CreatedAt = u.CreatedAt,
                LastLoginAt = u.LastLoginAt
            })
            .ToListAsync();

        return Ok(users);
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<UserDetailDto>> GetUser(int id)
    {
        var user = await _context.Users.FindAsync(id);
        if (user == null)
        {
            return NotFound(new { message = $"User with ID {id} not found." });
        }

        return Ok(new UserDetailDto
        {
            Id = user.Id,
            Username = user.Username,
            Password = user.Password,
            Role = user.Role,
            IsActive = user.IsActive,
            CreatedAt = user.CreatedAt,
            LastLoginAt = user.LastLoginAt
        });
    }

    [HttpPost]
    public async Task<ActionResult<UserDetailDto>> CreateUser([FromBody] CreateUserDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Username) || string.IsNullOrWhiteSpace(dto.Password))
        {
            return BadRequest(new { message = "Username and password are required." });
        }

        var normalizedUsername = dto.Username.Trim();
        var exists = await _context.Users.AnyAsync(u => u.Username.ToLower() == normalizedUsername.ToLower());
        if (exists)
        {
            return BadRequest(new { message = $"Username '{normalizedUsername}' is already taken." });
        }

        var role = dto.Role?.Trim() ?? "Captain";
        var validRoles = new[] { "SuperAdmin", "Admin", "Cashier", "Captain" };
        if (!validRoles.Contains(role, StringComparer.OrdinalIgnoreCase))
        {
            return BadRequest(new { message = $"Invalid role '{role}'. Allowed roles: {string.Join(", ", validRoles)}" });
        }

        // Standardize casing
        var matchedRole = validRoles.First(r => r.Equals(role, StringComparison.OrdinalIgnoreCase));

        var newUser = new User
        {
            Username = normalizedUsername,
            Password = dto.Password.Trim(),
            Role = matchedRole,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        _context.Users.Add(newUser);
        await _context.SaveChangesAsync();

        return CreatedAtAction(nameof(GetUser), new { id = newUser.Id }, new UserDetailDto
        {
            Id = newUser.Id,
            Username = newUser.Username,
            Password = newUser.Password,
            Role = newUser.Role,
            IsActive = newUser.IsActive,
            CreatedAt = newUser.CreatedAt,
            LastLoginAt = newUser.LastLoginAt
        });
    }

    [HttpPut("{id}")]
    public async Task<ActionResult<UserDetailDto>> UpdateUser(int id, [FromBody] UpdateUserDto dto)
    {
        var user = await _context.Users.FindAsync(id);
        if (user == null)
        {
            return NotFound(new { message = $"User with ID {id} not found." });
        }

        // Username update
        if (!string.IsNullOrWhiteSpace(dto.Username))
        {
            var normalizedUsername = dto.Username.Trim();
            if (!normalizedUsername.Equals(user.Username, StringComparison.OrdinalIgnoreCase))
            {
                var exists = await _context.Users.AnyAsync(u => u.Id != id && u.Username.ToLower() == normalizedUsername.ToLower());
                if (exists)
                {
                    return BadRequest(new { message = $"Username '{normalizedUsername}' is already taken." });
                }
                user.Username = normalizedUsername;
            }
        }

        // Password update
        if (!string.IsNullOrWhiteSpace(dto.Password))
        {
            user.Password = dto.Password.Trim();
        }

        // Role update
        if (!string.IsNullOrWhiteSpace(dto.Role))
        {
            var validRoles = new[] { "SuperAdmin", "Admin", "Cashier", "Captain" };
            if (!validRoles.Contains(dto.Role.Trim(), StringComparer.OrdinalIgnoreCase))
            {
                return BadRequest(new { message = $"Invalid role '{dto.Role}'. Allowed roles: {string.Join(", ", validRoles)}" });
            }

            var matchedRole = validRoles.First(r => r.Equals(dto.Role.Trim(), StringComparison.OrdinalIgnoreCase));

            // Prevent demoting the last active SuperAdmin
            if (user.Role == "SuperAdmin" && matchedRole != "SuperAdmin")
            {
                var otherSuperAdmins = await _context.Users.CountAsync(u => u.Id != id && u.Role == "SuperAdmin" && u.IsActive);
                if (otherSuperAdmins == 0)
                {
                    return BadRequest(new { message = "Cannot demote the only active SuperAdmin." });
                }
            }

            user.Role = matchedRole;
        }

        // IsActive update
        if (dto.IsActive.HasValue)
        {
            // Prevent deactivating the last active SuperAdmin
            if (!dto.IsActive.Value && user.Role == "SuperAdmin")
            {
                var otherSuperAdmins = await _context.Users.CountAsync(u => u.Id != id && u.Role == "SuperAdmin" && u.IsActive);
                if (otherSuperAdmins == 0)
                {
                    return BadRequest(new { message = "Cannot deactivate the only active SuperAdmin." });
                }
            }

            user.IsActive = dto.IsActive.Value;
        }

        await _context.SaveChangesAsync();

        return Ok(new UserDetailDto
        {
            Id = user.Id,
            Username = user.Username,
            Password = user.Password,
            Role = user.Role,
            IsActive = user.IsActive,
            CreatedAt = user.CreatedAt,
            LastLoginAt = user.LastLoginAt
        });
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteUser(int id)
    {
        var user = await _context.Users.FindAsync(id);
        if (user == null)
        {
            return NotFound(new { message = $"User with ID {id} not found." });
        }

        // Prevent deleting the last SuperAdmin
        if (user.Role == "SuperAdmin")
        {
            var totalSuperAdmins = await _context.Users.CountAsync(u => u.Role == "SuperAdmin");
            if (totalSuperAdmins <= 1)
            {
                return BadRequest(new { message = "Cannot delete the only SuperAdmin account." });
            }
        }

        _context.Users.Remove(user);
        await _context.SaveChangesAsync();

        return Ok(new { message = $"User '{user.Username}' deleted successfully." });
    }
}
