using System;
using System.ComponentModel.DataAnnotations;

namespace InvoiceManagement.API.Models
{
    public class Product
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public string ProductName { get; set; } = string.Empty;

        [Required]
        public string CategoryName { get; set; } = string.Empty;

        [Required]
        public string HsnCode { get; set; } = string.Empty;

        [Required]
        public double UnitPrice { get; set; }

        public int GstPercent { get; set; } = 18;

        public string Barcode { get; set; } = string.Empty;

        public int StockQuantity { get; set; } = 0;

        [Required]
        public string Unit { get; set; } = "Pcs";

        [Required]
        public string Description { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
