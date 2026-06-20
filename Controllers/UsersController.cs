using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using InvoiceManagement.API.Data;
using InvoiceManagement.API.Models;

namespace InvoiceManagement.API.Controllers
{
    [ApiController]
    [Route("api/users")]
    [Authorize] // Protected endpoint requiring valid JWT security token
    public class UsersController : ControllerBase
    {
        private readonly InvoiceDbContext _context;

        public class CreateUserDto
        {
            public string Name { get; set; } = string.Empty;
            public string Email { get; set; } = string.Empty;
            public string Password { get; set; } = string.Empty;
            public int? RoleId { get; set; }
        }

        public class UpdateUserDto
        {
            public string Name { get; set; } = string.Empty;
            public string Email { get; set; } = string.Empty;
            public string? Password { get; set; } // Optional: only update if provided
            public int? RoleId { get; set; }
            public bool? IsActive { get; set; }
        }

        public UsersController(InvoiceDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<object>>> GetUsers()
        {
            // Schema for IsActive is already present

            var users = await _context.Users.ToListAsync();
            var roles = await _context.Roles.ToDictionaryAsync(r => r.Id, r => r.Name);

            var result = users.Select(u => new
            {
                u.Id,
                u.Name,
                u.Email,
                u.CreatedAt,
                u.IsActive,
                RoleId = u.RoleId,
                RoleName = (u.RoleId == null) ? "No Role" : (roles.ContainsKey(u.RoleId ?? 0) ? roles[u.RoleId ?? 0] : "Unknown Role")
            });

            return Ok(result);
        }

        [HttpPost]
        public async Task<ActionResult<User>> CreateUser([FromBody] CreateUserDto dto)
        {
            if (string.IsNullOrWhiteSpace(dto.Name) || string.IsNullOrWhiteSpace(dto.Email) || string.IsNullOrWhiteSpace(dto.Password))
            {
                return BadRequest(new { message = "Name, Email, and Password are required." });
            }

            var email = dto.Email.Trim().ToLower();

            // Check if user already exists
            if (await _context.Users.AnyAsync(u => u.Email == email))
            {
                return BadRequest(new { message = "A user with this email already exists." });
            }

            var user = new User
            {
                
                Name = dto.Name.Trim(),
                Email = email,
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password),
                CreatedAt = DateTime.UtcNow,
                RoleId = dto.RoleId
            };

            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            return Ok(user);
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateUser(int id, [FromBody] UpdateUserDto dto)
        {
            var user = await _context.Users.FindAsync(id);
            if (user == null)
            {
                return NotFound(new { message = "User not found." });
            }

            if (string.IsNullOrWhiteSpace(dto.Name) || string.IsNullOrWhiteSpace(dto.Email))
            {
                return BadRequest(new { message = "Name and Email are required." });
            }

            var email = dto.Email.Trim().ToLower();

            // Check if email is already taken by another user
            if (await _context.Users.AnyAsync(u => u.Email == email && u.Id != id))
            {
                return BadRequest(new { message = "A user with this email already exists." });
            }

            user.Name = dto.Name.Trim();
            user.Email = email;
            user.RoleId = dto.RoleId;
            
            if (dto.IsActive.HasValue)
            {
                user.IsActive = dto.IsActive.Value;
            }

            // Only update password if a new one is provided
            if (!string.IsNullOrWhiteSpace(dto.Password))
            {
                if (dto.Password.Length < 6)
                {
                    return BadRequest(new { message = "Password must be at least 6 characters." });
                }
                user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password);
            }

            await _context.SaveChangesAsync();

            return Ok(new { message = "User updated successfully." });
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteUser(int id)
        {
            var user = await _context.Users.FindAsync(id);
            if (user == null)
            {
                return NotFound(new { message = "User not found." });
            }

            _context.Users.Remove(user);
            await _context.SaveChangesAsync();

            return Ok(new { message = "User deleted successfully." });
        }
    }
}
