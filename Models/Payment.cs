using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace InvoiceManagement.API.Models
{
    public class Payment
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public string PaymentNumber { get; set; } = string.Empty;

        [Required]
        public int InvoiceId { get; set; }

        [Required]
        public string InvoiceNumber { get; set; } = string.Empty;

        [Required]
        public int CustomerId { get; set; }

        [Required]
        public string CustomerName { get; set; } = string.Empty;

        public double Amount { get; set; }

        [Required]
        public string PaymentDate { get; set; } = string.Empty;

        [Required]
        public string PaymentMode { get; set; } = string.Empty; // "Cash", "UPI", "Bank Transfer", "Credit Card"

        public string TransactionRef { get; set; } = string.Empty;
        public string Notes { get; set; } = string.Empty;
        public string VisualSlipPath { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // Navigation Property referencing Invoice Parent
        [ForeignKey("InvoiceId")]
        [JsonIgnore]
        public Invoice? Invoice { get; set; }
    }
}
