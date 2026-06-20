using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace InvoiceManagement.API.Models
{
    public class Invoice
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public string InvoiceNumber { get; set; } = string.Empty;

        public string? QuotationNumber { get; set; }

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

        [Required]
        public string PaymentTerms { get; set; } = string.Empty;

        [Required]
        public string InvoiceDate { get; set; } = string.Empty;

        [Required]
        public string DueDate { get; set; } = string.Empty;

        public string Currency { get; set; } = "INR";

        public double SubTotal { get; set; }
        public double DiscountAmount { get; set; }
        public double GstAmount { get; set; }
        public double ShippingCharges { get; set; } = 0.0;
        public double RoundOff { get; set; } = 0.0;
        public double GrandTotal { get; set; }

        public double PaidAmount { get; set; } = 0.0;
        public double BalanceAmount { get; set; }

        public string PaymentMode { get; set; } = "None"; // "Cash", "UPI", "Bank Transfer", "Credit Card", "None"
        public string TransactionRef { get; set; } = string.Empty;

        public string Status { get; set; } = "Pending"; // "Draft", "Paid", "Pending", "Partial Paid", "Cancelled", "Overdue"
        public string Notes { get; set; } = string.Empty;

        [Required]
        public string TermsConditions { get; set; } = string.Empty;

        [Required]
        public string CreatedBy { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // Visual Relation Mapping for EF Core
        public List<InvoiceItem> Items { get; set; } = new List<InvoiceItem>();
        public List<Payment> Payments { get; set; } = new List<Payment>();
    }
}
