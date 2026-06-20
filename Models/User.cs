using System;
using System.ComponentModel.DataAnnotations;

namespace InvoiceManagement.API.Models
{
    public class User
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required]
        public string PasswordHash { get; set; } = string.Empty;

        [Required]
        public string Name { get; set; } = string.Empty;


        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // Dynamic Role Based Access Control
        public int? RoleId { get; set; }

        // Security / Status
        public bool IsActive { get; set; } = true;

        // Password Reset Flow
        public string? ResetOtp { get; set; }
        public DateTime? ResetOtpExpiry { get; set; }
    }
}
