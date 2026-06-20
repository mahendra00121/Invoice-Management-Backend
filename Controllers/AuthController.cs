using System;
using System.Linq;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using Microsoft.IdentityModel.Tokens;
using InvoiceManagement.API.Data;
using InvoiceManagement.API.Models;
using InvoiceManagement.API.Services;

namespace InvoiceManagement.API.Controllers
{
    [ApiController]
    [Route("api/auth")]
    public class AuthController : ControllerBase
    {
        private readonly InvoiceDbContext _context;
        private readonly IConfiguration _config;
        private readonly IEmailService _emailService;

        public AuthController(InvoiceDbContext context, IConfiguration config, IEmailService emailService)
        {
            _context = context;
            _config = config;
            _emailService = emailService;
        }

        public class LoginRequest
        {
            public string Email { get; set; } = string.Empty;
            public string Password { get; set; } = string.Empty;
        }

        public class ForgotPasswordRequest
        {
            public string Email { get; set; } = string.Empty;
        }

        public class VerifyOtpRequest
        {
            public string Email { get; set; } = string.Empty;
            public string Otp { get; set; } = string.Empty;
        }

        public class ResetPasswordRequest
        {
            public string Email { get; set; } = string.Empty;
            public string Otp { get; set; } = string.Empty;
            public string NewPassword { get; set; } = string.Empty;
        }

        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password))
            {
                return BadRequest(new { message = "Email and Password are required." });
            }

            if (request.Password.Length < 6)
            {
                return BadRequest(new { message = "Password must be at least 6 characters." });
            }

            // Clean email
            var email = request.Email.Trim().ToLower();

            // Authenticate strictly against the database
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == request.Email);
            if (user == null)
            {
                return Unauthorized(new { message = "Invalid email or password." });
            }

            bool isPasswordValid = BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash);
            if (!isPasswordValid)
            {
                return Unauthorized(new { message = "Invalid email or password." });
            }

            // Security check: Verify if the account is active
            if (!user.IsActive)
            {
                return Unauthorized(new { message = "Your account has been suspended by the administrator. Please contact support." });
            }

            // Fetch Role if assigned
            Role userRole = null;
            if (!(user.RoleId == null))
            {
                userRole = await _context.Roles.FirstOrDefaultAsync(r => r.Id == user.RoleId);
            }
            
            var permissions = userRole?.Permissions ?? "";
            var roleName = userRole?.Name ?? "No Role";

            // Generate cryptographically signed secure JWT signature token
            var tokenHandler = new JwtSecurityTokenHandler();
            var jwtKey = _config["JWT_SECRET"] ?? "super-secret-jwt-key-for-invoice-management-workspace-security";
            var key = Encoding.UTF8.GetBytes(jwtKey);

            var tokenDescriptor = new SecurityTokenDescriptor
            {
                Subject = new ClaimsIdentity(new[]
                {
                    new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                    new Claim(ClaimTypes.Email, user.Email),
                    new Claim(ClaimTypes.Name, user.Name),
                    new Claim(ClaimTypes.Role, roleName)
                }),
                Expires = DateTime.UtcNow.AddDays(7),
                SigningCredentials = new SigningCredentials(new SymmetricSecurityKey(key), SecurityAlgorithms.HmacSha256Signature)
            };

            var token = tokenHandler.CreateToken(tokenDescriptor);
            var tokenString = tokenHandler.WriteToken(token);

            return Ok(new
            {
                token = tokenString,
                id = user.Id,
                name = user.Name,
                email = user.Email,
                role = roleName,
                permissions = permissions
            });
        }

        [HttpPost("forgot-password")]
        public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordRequest request)
        {
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == request.Email.Trim().ToLower());
            if (user == null)
            {
                // We return Ok even if user not found to prevent email enumeration attacks
                return Ok(new { message = "If the email is registered, an OTP has been sent." });
            }

            // Generate 6 digit OTP
            var random = new Random();
            var otp = random.Next(100000, 999999).ToString();

            user.ResetOtp = otp;
            user.ResetOtpExpiry = DateTime.UtcNow.AddMinutes(10); // Valid for 10 minutes
            await _context.SaveChangesAsync();

            // Send email using SMTP
            string emailBody = $@"
                <div style='font-family: Arial, sans-serif; padding: 20px; border: 1px solid #eee; border-radius: 10px; max-width: 500px; margin: auto;'>
                    <h2 style='color: #6366f1;'>Invoice Management</h2>
                    <p>Hello,</p>
                    <p>We received a request to reset your password. Here is your One-Time Password (OTP):</p>
                    <div style='background: #f4f4f5; padding: 15px; text-align: center; font-size: 24px; font-weight: bold; letter-spacing: 5px; border-radius: 5px; margin: 20px 0;'>
                        {otp}
                    </div>
                    <p>This OTP is valid for <strong>10 minutes</strong>. Do not share it with anyone.</p>
                    <p style='color: #888; font-size: 12px; margin-top: 30px;'>If you didn't request this, you can safely ignore this email.</p>
                </div>";

            await _emailService.SendEmailAsync(user.Email, "Your Password Reset OTP", emailBody);

            return Ok(new { message = "If the email is registered, an OTP has been sent." });
        }

        [HttpPost("verify-otp")]
        public async Task<IActionResult> VerifyOtp([FromBody] VerifyOtpRequest request)
        {
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == request.Email.Trim().ToLower());
            if (user == null || user.ResetOtp != request.Otp)
            {
                return BadRequest(new { message = "Invalid OTP." });
            }

            if (user.ResetOtpExpiry < DateTime.UtcNow)
            {
                return BadRequest(new { message = "OTP has expired. Please request a new one." });
            }

            return Ok(new { message = "OTP verified successfully." });
        }

        [HttpPost("reset-password")]
        public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.NewPassword) || request.NewPassword.Length < 6)
            {
                return BadRequest(new { message = "Password must be at least 6 characters." });
            }

            var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == request.Email.Trim().ToLower());
            if (user == null || user.ResetOtp != request.Otp || user.ResetOtpExpiry < DateTime.UtcNow)
            {
                return BadRequest(new { message = "Invalid or expired OTP." });
            }

            // Generate new Hash
            user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.NewPassword);
            
            // Clear OTP
            user.ResetOtp = null;
            user.ResetOtpExpiry = null;
            
            await _context.SaveChangesAsync();

            return Ok(new { message = "Password has been reset successfully. You can now login." });
        }
    }
}
