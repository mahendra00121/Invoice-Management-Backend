using System;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using InvoiceManagement.API.Models;

namespace InvoiceManagement.API.Data
{
    public static class DbInitializer
    {
        public static void Initialize(InvoiceDbContext context)
        {
            try {
                context.Database.ExecuteSqlRaw(@"IF NOT EXISTS (SELECT * FROM sysobjects WHERE name='AuditLog' and xtype='U') 
                    CREATE TABLE [AuditLog] ( 
                        [Id] int NOT NULL IDENTITY, 
                        [UserId] int NULL, 
                        [UserName] nvarchar(max) NULL, 
                        [Action] nvarchar(100) NOT NULL, 
                        [EntityName] nvarchar(100) NOT NULL, 
                        [EntityId] nvarchar(max) NULL, 
                        [Details] nvarchar(max) NULL, 
                        [Timestamp] datetime2 NOT NULL, 
                        CONSTRAINT [PK_AuditLog] PRIMARY KEY ([Id]) 
                    );");
            } catch {}
            // Ensure database is created and migrations are applied
                                                context.Database.EnsureCreated();

            // Create Settings table dynamically if it doesn't exist (to avoid EnsureCreated migration issues)
            

            // Seed default settings if empty
            if (!context.Settings.Any())
            {
                context.Settings.Add(new Setting());
                context.SaveChanges();
            }

            // Seed Roles
            if (!context.Roles.Any())
            {
                context.Roles.AddRange(
                    new Role {  Name = "Super Admin", Description = "Full System Access", IsSystemRole = true, Permissions = "Dashboard.Full,Customers.CRUD,Products.CRUD,Quotations.CRUD,Invoices.CRUD,Payments.CRUD,Reports.Full,Users.CRUD,Roles.CRUD,Settings.CRUD" },
                    new Role {  Name = "Sales Executive", Description = "Mostly handles quotations and customers", IsSystemRole = true, Permissions = "Dashboard.Limited,Customers.CRUD,Products.View,Quotations.CRUD,Invoices.View" },
                    new Role {  Name = "Accountant", Description = "Handles billing and payments", IsSystemRole = true, Permissions = "Dashboard.Limited,Customers.View,Invoices.CRUD,Payments.CRUD,Reports.Full" },
                    new Role {  Name = "Manager", Description = "Approval role", IsSystemRole = true, Permissions = "Dashboard.Limited,Quotations.Approve,Invoices.View,Reports.Full" },
                    new Role {  Name = "Viewer / Staff", Description = "Read-only access", IsSystemRole = true, Permissions = "Dashboard.View,Customers.View,Products.View,Quotations.View,Invoices.View" }
                );
                context.SaveChanges();
            }

            // Database wiping logic removed to allow real user records and data to persist

            // 1. (Removed Default Users Seeding to strictly rely on actual database records)

            // 2. Seed Customer Master registries if empty
            if (!context.Customers.Any())
            {
                context.Customers.AddRange(
                    new Customer
                    {
                        CompanyName = "Acme Technologies Pvt Ltd",
                        ContactPerson = "John Doe",
                        Phone = "9876543210",
                        Email = "john.doe@acme.com",
                        GstNumber = "27AAAAA1111A1Z1", // Maharashtra GSTIN
                        Address = "101, Tech Park, Bandra Kurla Complex",
                        City = "Mumbai",
                        State = "Maharashtra",
                        Pincode = "400051",
                        CreatedAt = DateTime.UtcNow
                    },
                    new Customer
                    {
                        CompanyName = "Tata Consultancy Services Ltd",
                        ContactPerson = "Rajesh Gopinathan",
                        Phone = "9988776655",
                        Email = "rajesh.g@tcs.com",
                        GstNumber = "07BBBBB2222B2Z2", // Delhi GSTIN
                        Address = "TCS House, Raveline Street",
                        City = "New Delhi",
                        State = "Delhi",
                        Pincode = "110001",
                        CreatedAt = DateTime.UtcNow
                    }
                );
                context.SaveChanges();
            }

            // 3. Seed Product master lists if empty
            if (!context.Products.Any())
            {
                context.Products.AddRange(
                    new Product
                    {
                        
                        ProductName = "Enterprise Software License",
                        CategoryName = "Software",
                        HsnCode = "997331", // SAC/HSN for software
                        UnitPrice = 45000.0,
                        GstPercent = 18,
                        StockQuantity = 100,
                        Unit = "Pcs",
                        Description = "Multi-user enterprise license keys.",
                        CreatedAt = DateTime.UtcNow
                    },
                    new Product
                    {
                        
                        ProductName = "MacBook Pro M3 Max",
                        CategoryName = "Software",
                        HsnCode = "84713010",
                        UnitPrice = 249999.0,
                        GstPercent = 18,
                        StockQuantity = 15,
                        Unit = "Pcs",
                        Description = "Premium high-performance developer laptops.",
                        CreatedAt = DateTime.UtcNow
                    },
                    new Product
                    {
                        
                        ProductName = "Dell UltraSharp 32 Monitor",
                        CategoryName = "Software",
                        HsnCode = "85285200",
                        UnitPrice = 54999.0,
                        GstPercent = 18,
                        StockQuantity = 30,
                        Unit = "Pcs",
                        Description = "4K video conference monitor screen.",
                        CreatedAt = DateTime.UtcNow
                    }
                );
                context.SaveChanges();
            }

            // 4. Seed Quotations if empty
            if (!context.Quotations.Any())
            {
                var customer = context.Customers.FirstOrDefault(c => c.CompanyName.Contains("Acme"));
                var product = context.Products.FirstOrDefault(p => p.ProductName.Contains("Software"));

                if (customer != null && product != null)
                {
                    var quotationId = 1;
                    var quotation = new Quotation
                    {
                        
                        QuotationNumber = "QT-2026-0001",
                        CustomerId = customer.Id,
                        CustomerName = customer.CompanyName,
                        CustomerGSTIN = customer.GstNumber,
                        CustomerState = customer.State,
                        CustomerEmail = customer.Email,
                        CustomerAddress = customer.Address,
                        CustomerCity = customer.City,
                        CustomerPhone = customer.Phone,
                        ContactPerson = customer.ContactPerson,
                        ShippingAddress = customer.Address,
                        SalesPerson = "Rohan Mehta",
                        Currency = "INR",
                        QuotationDate = "2026-05-22",
                        ExpiryDate = "2026-06-22",
                        SubTotal = 45000.0,
                        DiscountAmount = 0.0,
                        GstAmount = 8100.0,
                        ShippingCharges = 0.0,
                        RoundOff = 0.0,
                        GrandTotal = 53100.0,
                        Status = "Draft",
                        Notes = "Draft quote for enterprise license.",
                        CreatedAt = DateTime.UtcNow
                    };

                    quotation.Items.Add(new QuotationItem
                    {
                        
                        
                        ProductId = product.Id,
                        ProductName = product.ProductName,
                        Description = product.Description,
                        Quantity = 1,
                        Unit = product.Unit,
                        UnitPrice = product.UnitPrice,
                        GstPercent = product.GstPercent,
                        DiscountType = "Percentage",
                        DiscountValue = 0.0,
                        LineTotal = 53100.0
                    });

                    context.Quotations.Add(quotation);
                    context.SaveChanges();
                }
            }
        }
    }
}









