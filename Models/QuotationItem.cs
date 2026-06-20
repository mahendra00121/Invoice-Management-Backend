using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace InvoiceManagement.API.Models
{
    public class QuotationItem
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int QuotationId { get; set; }

        [Required]
        public int ProductId { get; set; }

        [Required]
        public string ProductName { get; set; } = string.Empty;

        [Required]
        public string Description { get; set; } = string.Empty;

        public int Quantity { get; set; }

        [Required]
        public string Unit { get; set; } = "Pcs";

        public double UnitPrice { get; set; }
        public int GstPercent { get; set; }

        [Required]
        public string DiscountType { get; set; } = "Percentage"; // "Percentage", "Flat"
        public double DiscountValue { get; set; } = 0.0;

        public double LineTotal { get; set; }

        // Navigation Property back-referencing Quotation Parent
        [ForeignKey("QuotationId")]
        [JsonIgnore]
        public Quotation? Quotation { get; set; }
    }
}
