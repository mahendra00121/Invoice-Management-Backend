using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace InvoiceManagement.API.Models
{
    public class AuditLog
    {
        [Key]
        public int Id { get; set; }

        public int? UserId { get; set; }
        public string? UserName { get; set; }

        [Required]
        [MaxLength(100)]
        public string Action { get; set; } = string.Empty; // e.g. "Create", "Update", "Delete"

        [Required]
        [MaxLength(100)]
        public string EntityName { get; set; } = string.Empty; // e.g. "Invoice", "Customer"

        public string? EntityId { get; set; } // The ID of the item that was changed

        public string? Details { get; set; } // Extra details like JSON or description

        public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    }
}
