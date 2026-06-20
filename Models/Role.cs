   using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace InvoiceManagement.API.Models
{
    public class Role
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public string Name { get; set; } = string.Empty;

        public string Description { get; set; } = string.Empty;

        // Comma-separated list of permissions (e.g., "Customers.View, Customers.Edit, Invoices.Full")
        public string Permissions { get; set; } = string.Empty;

        public bool IsSystemRole { get; set; } = false; // System roles like Super Admin cannot be deleted
    }
}
