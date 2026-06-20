using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using InvoiceManagement.API.Data;
using InvoiceManagement.API.Models;

namespace InvoiceManagement.API.Controllers
{
    [ApiController]
    [Route("api/invoices")]
    [Authorize] // Protected endpoint requiring valid JWT security token
    public class InvoicesController : ControllerBase
    {
        private readonly InvoiceDbContext _context;

        public class InvoiceItemDto
        {
            public int ProductId { get; set; }
            public string ProductName { get; set; } = string.Empty;
            public string Description { get; set; } = string.Empty;
            public int Quantity { get; set; }
            public string Unit { get; set; } = "Pcs";
            public double UnitPrice { get; set; }
            public int GstPercent { get; set; }
            public string DiscountType { get; set; } = "Percentage";
            public double DiscountValue { get; set; }
            public double LineTotal { get; set; }
        }



    

        public class InvoiceDto
        {
            public int? Id { get; set; }
            public string InvoiceNumber { get; set; } = string.Empty;
            public string? QuotationNumber { get; set; }
            public int CustomerId { get; set; }
            public string CustomerName { get; set; } = string.Empty;
            public string CustomerGSTIN { get; set; } = string.Empty;
            public string CustomerState { get; set; } = string.Empty;
            public string CustomerEmail { get; set; } = string.Empty;
            public string CustomerAddress { get; set; } = string.Empty;
            public string CustomerCity { get; set; } = string.Empty;
            public string CustomerPhone { get; set; } = string.Empty;
            public string ContactPerson { get; set; } = string.Empty;
            public string ShippingAddress { get; set; } = string.Empty;
            public string SalesPerson { get; set; } = string.Empty;
            public string PaymentTerms { get; set; } = string.Empty;
            public string InvoiceDate { get; set; } = string.Empty;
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
            public string PaymentMode { get; set; } = "None";
            public string TransactionRef { get; set; } = string.Empty;
            public string Status { get; set; } = "Pending";
            public string Notes { get; set; } = string.Empty;
            public string TermsConditions { get; set; } = string.Empty;
            public string CreatedBy { get; set; } = string.Empty;
            public List<InvoiceItemDto> Items { get; set; } = new List<InvoiceItemDto>();
        }

        public class SendEmailRequestDto
        {
            public string PdfBase64 { get; set; } = string.Empty;
        }

        public InvoicesController(InvoiceDbContext context)
        {
            _context = context;
        }

        public class PagedResult<T>
        {
            public List<T> Items { get; set; } = new List<T>();
            public int TotalCount { get; set; }
            public int Page { get; set; }
            public int PageSize { get; set; }
            public int TotalPages => (int)Math.Ceiling((double)TotalCount / PageSize);
        }

        [HttpGet("paged")]
        public async Task<ActionResult<PagedResult<Invoice>>> GetPagedInvoices(
            [FromQuery] int page = 1, 
            [FromQuery] int pageSize = 10, 
            [FromQuery] string? search = null, 
            [FromQuery] string? status = "All")
        {
            var query = _context.Invoices.AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                search = search.ToLower();
                query = query.Where(i => 
                    i.InvoiceNumber.ToLower().Contains(search) || 
                    (i.QuotationNumber != null && i.QuotationNumber.ToLower().Contains(search)) ||
                    i.CustomerName.ToLower().Contains(search));
            }

            if (!string.IsNullOrWhiteSpace(status) && status != "All")
            {
                query = query.Where(i => i.Status == status);
            }

            var totalCount = await query.CountAsync();

            var items = await query
                .Include(i => i.Items)
                .Include(i => i.Payments)
                .OrderByDescending(i => i.CreatedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return Ok(new PagedResult<Invoice>
            {
                Items = items,
                TotalCount = totalCount,
                Page = page,
                PageSize = pageSize
            });
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<Invoice>>> GetInvoices()
        {
            return await _context.Invoices
                .Include(i => i.Items)
                .Include(i => i.Payments)
                .OrderByDescending(i => i.CreatedAt)
                .ToListAsync();
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<Invoice>> GetInvoice(int id)
        {
            var invoice = await _context.Invoices
                .Include(i => i.Items)
                .Include(i => i.Payments)
                .FirstOrDefaultAsync(i => i.Id == id);

            if (invoice == null)
            {
                return NotFound(new { message = "Invoice not found." });
            }
            return invoice;
        }

        [HttpPost]
        public async Task<ActionResult<Invoice>> CreateInvoice([FromBody] InvoiceDto dto)
        {
            if (string.IsNullOrWhiteSpace(dto.InvoiceNumber) || (dto.CustomerId <= 0))
            {
                return BadRequest(new { message = "Invoice Number and Customer ID are required." });
            }

            // Verify unique invoice number
            bool exists = await _context.Invoices.AnyAsync(i => i.InvoiceNumber == dto.InvoiceNumber);
            if (exists)
            {
                return BadRequest(new { message = $"Invoice number '{dto.InvoiceNumber}' is already registered." });
            }

            var invoice = new Invoice
            {
                
                InvoiceNumber = dto.InvoiceNumber.Trim(),
                QuotationNumber = dto.QuotationNumber,
                CustomerId = dto.CustomerId,
                CustomerName = dto.CustomerName,
                CustomerGSTIN = dto.CustomerGSTIN,
                CustomerState = dto.CustomerState,
                CustomerEmail = dto.CustomerEmail,
                CustomerAddress = dto.CustomerAddress,
                CustomerCity = dto.CustomerCity,
                CustomerPhone = dto.CustomerPhone,
                ContactPerson = dto.ContactPerson,
                ShippingAddress = dto.ShippingAddress,
                SalesPerson = dto.SalesPerson,
                PaymentTerms = dto.PaymentTerms,
                InvoiceDate = dto.InvoiceDate,
                DueDate = dto.DueDate,
                Currency = dto.Currency,
                SubTotal = dto.SubTotal,
                DiscountAmount = dto.DiscountAmount,
                GstAmount = dto.GstAmount,
                ShippingCharges = dto.ShippingCharges,
                RoundOff = dto.RoundOff,
                GrandTotal = dto.GrandTotal,
                PaidAmount = dto.PaidAmount,
                BalanceAmount = dto.GrandTotal - dto.PaidAmount,
                PaymentMode = dto.PaymentMode,
                TransactionRef = dto.TransactionRef,
                Status = dto.Status,
                Notes = dto.Notes,
                TermsConditions = dto.TermsConditions,
                CreatedBy = dto.CreatedBy,
                CreatedAt = DateTime.UtcNow
            };

            // Re-calculate balance and status based on paid amount
            if (invoice.PaidAmount >= invoice.GrandTotal)
            {
                invoice.Status = "Paid";
                invoice.BalanceAmount = 0.0;
            }
            else if (invoice.PaidAmount > 0)
            {
                invoice.Status = "Partial Paid";
                invoice.BalanceAmount = invoice.GrandTotal - invoice.PaidAmount;
            }
            else
            {
                invoice.Status = "Pending";
                invoice.BalanceAmount = invoice.GrandTotal;
            }

            foreach (var itemDto in dto.Items)
            {
                invoice.Items.Add(new InvoiceItem
                {
                    
                    InvoiceId = invoice.Id,
                    ProductId = itemDto.ProductId,
                    ProductName = itemDto.ProductName,
                    Description = itemDto.Description,
                    Quantity = itemDto.Quantity,
                    Unit = itemDto.Unit,
                    UnitPrice = itemDto.UnitPrice,
                    GstPercent = itemDto.GstPercent,
                    DiscountType = itemDto.DiscountType,
                    DiscountValue = itemDto.DiscountValue,
                    LineTotal = itemDto.LineTotal
                });
            }

            _context.Invoices.Add(invoice);

            // Deduct stock for finalized invoices
            if (invoice.Status != "Draft")
            {
                foreach (var item in invoice.Items)
                {
                    if (item.ProductId > 0)
                    {
                        var product = await _context.Products.FindAsync(item.ProductId);
                        if (product != null)
                        {
                            product.StockQuantity -= item.Quantity;
                        }
                    }
                }
            }

            if (invoice.PaidAmount > 0)
            {
                var paymentNumber = "PAY-" + DateTime.UtcNow.Year + "-" + Guid.NewGuid().ToString().Substring(0, 4).ToUpper();
                var payment = new Payment
                {
                    PaymentNumber = paymentNumber,
                    InvoiceId = invoice.Id,
                    InvoiceNumber = invoice.InvoiceNumber,
                    CustomerId = invoice.CustomerId,
                    CustomerName = invoice.CustomerName,
                    Amount = invoice.PaidAmount,
                    PaymentDate = invoice.InvoiceDate,
                    PaymentMode = string.IsNullOrWhiteSpace(invoice.PaymentMode) || invoice.PaymentMode == "None" ? "Cash" : invoice.PaymentMode,
                    TransactionRef = string.IsNullOrWhiteSpace(invoice.TransactionRef) ? "Advance Payment" : invoice.TransactionRef,
                    Notes = "Initial payment captured upon invoice creation",
                    CreatedAt = DateTime.UtcNow
                };
                _context.Payments.Add(payment);
            }

            await _context.SaveChangesAsync();
            return Ok(invoice);
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateInvoice(int id, [FromBody] InvoiceDto dto)
        {
            var invoice = await _context.Invoices
                .Include(i => i.Items)
                .FirstOrDefaultAsync(i => i.Id == id || i.InvoiceNumber == dto.InvoiceNumber);

            if (invoice == null)
            {
                return NotFound(new { message = "Invoice not found." });
            }

            // Restore stocks first before recreating items
            foreach (var oldItem in invoice.Items)
            {
                var product = await _context.Products.FindAsync(oldItem.ProductId);
                if (product != null)
                {
                    product.StockQuantity += oldItem.Quantity;
                }
            }

            invoice.CustomerId = dto.CustomerId;
            invoice.CustomerName = dto.CustomerName;
            invoice.CustomerGSTIN = dto.CustomerGSTIN;
            invoice.CustomerState = dto.CustomerState;
            invoice.CustomerEmail = dto.CustomerEmail;
            invoice.CustomerAddress = dto.CustomerAddress;
            invoice.CustomerCity = dto.CustomerCity;
            invoice.CustomerPhone = dto.CustomerPhone;
            invoice.ContactPerson = dto.ContactPerson;
            invoice.ShippingAddress = dto.ShippingAddress;
            invoice.SalesPerson = dto.SalesPerson;
            invoice.PaymentTerms = dto.PaymentTerms;
            invoice.InvoiceDate = dto.InvoiceDate;
            invoice.DueDate = dto.DueDate;
            invoice.Currency = dto.Currency;
            invoice.SubTotal = dto.SubTotal;
            invoice.DiscountAmount = dto.DiscountAmount;
            invoice.GstAmount = dto.GstAmount;
            invoice.ShippingCharges = dto.ShippingCharges;
            invoice.RoundOff = dto.RoundOff;
            invoice.GrandTotal = dto.GrandTotal;
            invoice.PaidAmount = dto.PaidAmount;
            invoice.BalanceAmount = dto.GrandTotal - dto.PaidAmount;
            invoice.PaymentMode = dto.PaymentMode;
            invoice.TransactionRef = dto.TransactionRef;
            invoice.Status = dto.Status;
            invoice.Notes = dto.Notes;
            invoice.TermsConditions = dto.TermsConditions;

            // Re-calculate balance and status
            if (invoice.PaidAmount >= invoice.GrandTotal)
            {
                invoice.Status = "Paid";
                invoice.BalanceAmount = 0.0;
            }
            else if (invoice.PaidAmount > 0)
            {
                invoice.Status = "Partial Paid";
                invoice.BalanceAmount = invoice.GrandTotal - invoice.PaidAmount;
            }
            else
            {
                invoice.Status = "Pending";
                invoice.BalanceAmount = invoice.GrandTotal;
            }

            // Clear old items and rebuild with new stock deductions
            _context.InvoiceItems.RemoveRange(invoice.Items);

            foreach (var itemDto in dto.Items)
            {
                _context.InvoiceItems.Add(new InvoiceItem
                {
                    
                    InvoiceId = invoice.Id,
                    ProductId = itemDto.ProductId,
                    ProductName = itemDto.ProductName,
                    Description = itemDto.Description,
                    Quantity = itemDto.Quantity,
                    Unit = itemDto.Unit,
                    UnitPrice = itemDto.UnitPrice,
                    GstPercent = itemDto.GstPercent,
                    DiscountType = itemDto.DiscountType,
                    DiscountValue = itemDto.DiscountValue,
                    LineTotal = itemDto.LineTotal
                });

                var product = await _context.Products.FindAsync(itemDto.ProductId);
                if (product != null)
                {
                    product.StockQuantity = Math.Max(0, product.StockQuantity - itemDto.Quantity);
                }
            }

            await _context.SaveChangesAsync();
            return Ok(invoice);
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteInvoice(int id)
        {
            var invoice = await _context.Invoices
                .Include(i => i.Items)
                .FirstOrDefaultAsync(i => i.Id == id);

            if (invoice == null)
            {
                return NotFound(new { message = "Invoice not found." });
            }

            // Restore stock quantities
            foreach (var item in invoice.Items)
            {
                var product = await _context.Products.FindAsync(item.ProductId);
                if (product != null)
                {
                    product.StockQuantity += item.Quantity;
                }
            }

            _context.Invoices.Remove(invoice);
            await _context.SaveChangesAsync();

            return Ok(new { message = "Invoice deleted successfully." });
        }

        [HttpPost("{id}/send-email")]
        public async Task<IActionResult> SendEmail(int id, [FromBody] SendEmailRequestDto dto, [FromServices] InvoiceManagement.API.Services.IEmailService emailService)
        {
            var invoice = await _context.Invoices.FirstOrDefaultAsync(i => i.Id == id);
            if (invoice == null) return NotFound(new { message = "Invoice not found." });
            if (string.IsNullOrWhiteSpace(invoice.CustomerEmail)) return BadRequest(new { message = "Customer has no email address configured." });
            if (string.IsNullOrWhiteSpace(dto.PdfBase64)) return BadRequest(new { message = "PDF document is required." });

            try
            {
                var base64Data = dto.PdfBase64;
                if (base64Data.Contains(","))
                {
                    base64Data = base64Data.Substring(base64Data.IndexOf(",") + 1);
                }

                byte[] pdfBytes = Convert.FromBase64String(base64Data);

                string currencySymbol = invoice.Currency == "INR" ? "₹" : "$";

                string emailBody = $@"
                    <div style='font-family: Arial, sans-serif; padding: 20px; border: 1px solid #eee; border-radius: 10px; max-width: 600px; margin: auto;'>
                        <h2 style='color: #6366f1;'>Tax Invoice {invoice.InvoiceNumber}</h2>
                        <p>Dear <strong>{invoice.CustomerName}</strong>,</p>
                        <p>Please find attached your invoice <strong>{invoice.InvoiceNumber}</strong> for the amount of <strong>{currencySymbol}{invoice.GrandTotal:0.00}</strong>.</p>
                        <div style='background: #f4f4f5; padding: 15px; border-radius: 5px; margin: 20px 0;'>
                            <strong>Invoice Details:</strong><br/>
                            Status: {invoice.Status}<br/>
                            Due Date: {invoice.DueDate}<br/>
                            Amount Due: {currencySymbol}{invoice.BalanceAmount:0.00}
                        </div>
                        <p>Thank you for your business!</p>
                        <br/>
                        <p style='color: #888; font-size: 12px; margin-top: 30px;'>This is an automated email from the Invoice Management System.</p>
                    </div>";

                await emailService.SendEmailWithAttachmentAsync(
                    invoice.CustomerEmail, 
                    $"Invoice {invoice.InvoiceNumber}", 
                    emailBody, 
                    $"{invoice.InvoiceNumber}.pdf", 
                    pdfBytes
                );

                return Ok(new { message = "Email dispatched successfully." });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Failed to process email.", error = ex.Message });
            }
        }
    }
}



