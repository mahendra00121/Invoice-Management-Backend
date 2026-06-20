using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace InvoiceManagement.API.Models
{
    public class Quotation
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public string QuotationNumber { get; set; } = string.Empty;

        [Required]
        public int CustomerId { get; set; }

        [Required]
        public string CustomerName { get; set; } = string.Empty;

        [Required]
        public string CustomerGSTIN { get; set; } = string.Empty;

        [Required]
        public string CustomerState { get; set; } = string.Empty;

        [Required]
        public string CustomerEmail { get; set; } = string.Empty;

        [Required]
        public string CustomerAddress { get; set; } = string.Empty;

        [Required]
        public string CustomerCity { get; set; } = string.Empty;

        [Required]
        public string CustomerPhone { get; set; } = string.Empty;

        [Required]
        public string ContactPerson { get; set; } = string.Empty;

        [Required]
        public string ShippingAddress { get; set; } = string.Empty;

        [Required]
        public string SalesPerson { get; set; } = string.Empty;

        public string Currency { get; set; } = "INR";

        [Required]
        public string QuotationDate { get; set; } = string.Empty;

        [Required]
        public string ExpiryDate { get; set; } = string.Empty;

        public double SubTotal { get; set; }
        public double DiscountAmount { get; set; }
        public double GstAmount { get; set; }
        public double ShippingCharges { get; set; } = 0.0;
        public double RoundOff { get; set; } = 0.0;
        public double GrandTotal { get; set; }

        public string Status { get; set; } = "Draft"; // "Draft", "Sent", "Approved", "Rejected"
        public string Notes { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // Visual Relation Mapping for EF Core
        public List<QuotationItem> Items { get; set; } = new List<QuotationItem>();
    }
}
