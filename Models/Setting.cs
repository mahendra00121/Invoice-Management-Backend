using System;
using System.ComponentModel.DataAnnotations;

namespace InvoiceManagement.API.Models
{
    public class Setting
    {
        [Key]
        public int Id { get; set; }

        public string CompanyName { get; set; } = "Acme Corp Ltd.";
        public string TaxId { get; set; } = "27AADCB2230M1Z2";
        public string Address { get; set; } = "123 Business Avenue, Tech Park";
        public string ContactEmail { get; set; } = "billing@acmecorp.com";
        
        public string Currency { get; set; } = "INR";
        public string InvoicePrefix { get; set; } = "INV-";
        public string PaymentTerms { get; set; } = "Net 15";
        
        // Newly added fields
        public string? CompanyLogo { get; set; } = "";
        public string? BankName { get; set; } = "";
        public string? BankAccountNumber { get; set; } = "";
        public string? BankIfscCode { get; set; } = "";
        public string? UpiId { get; set; } = "";
        public string? AuthorizedSignature { get; set; } = "";
    }
}
