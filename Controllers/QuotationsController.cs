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
    [Route("api/quotations")]
    // [Authorize] // Protected endpoint requiring valid JWT security token
    public class QuotationsController : ControllerBase
    {
        private readonly InvoiceDbContext _context;

        public class QuotationItemDto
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

        public class QuotationDto
        {
            public string QuotationNumber { get; set; } = string.Empty;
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
            public string Currency { get; set; } = "INR";
            public string QuotationDate { get; set; } = string.Empty;
            public string ExpiryDate { get; set; } = string.Empty;
            public double SubTotal { get; set; }
            public double DiscountAmount { get; set; }
            public double GstAmount { get; set; }
            public double ShippingCharges { get; set; } = 0.0;
            public double RoundOff { get; set; } = 0.0;
            public double GrandTotal { get; set; }
            public string Status { get; set; } = "Draft";
            public string Notes { get; set; } = string.Empty;
            public List<QuotationItemDto> Items { get; set; } = new List<QuotationItemDto>();
        }

        public QuotationsController(InvoiceDbContext context)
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
        public async Task<ActionResult<PagedResult<Quotation>>> GetPagedQuotations(
            [FromQuery] int page = 1, 
            [FromQuery] int pageSize = 10, 
            [FromQuery] string? search = null, 
            [FromQuery] string? status = "All")
        {
            try { var query = _context.Quotations.AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                search = search.ToLower();
                query = query.Where(q => 
                    q.QuotationNumber.ToLower().Contains(search) || 
                    q.CustomerName.ToLower().Contains(search) || 
                    q.SalesPerson.ToLower().Contains(search));
            }

            if (!string.IsNullOrWhiteSpace(status) && status != "All")
            {
                query = query.Where(q => q.Status == status);
            }

            var totalCount = await query.CountAsync();

            var items = await query
                .Include(q => q.Items)
                .OrderByDescending(q => q.CreatedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return Ok(new PagedResult<Quotation>
            {
                Items = items,
                TotalCount = totalCount,
                Page = page,
                PageSize = pageSize
            });
            } catch (Exception ex) { return StatusCode(500, ex.ToString()); }
        }

        [HttpGet]
        [AllowAnonymous]
        public async Task<ActionResult<IEnumerable<Quotation>>> GetQuotations()
        {
            try {
                return await _context.Quotations
                    .Include(q => q.Items)
                    .OrderByDescending(q => q.CreatedAt)
                    .ToListAsync();
            } catch (Exception ex) { return StatusCode(500, ex.ToString()); }
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<Quotation>> GetQuotation(int id)
        {
            var quotation = await _context.Quotations
                .Include(q => q.Items)
                .FirstOrDefaultAsync(q => q.Id == id);

            if (quotation == null)
            {
                return NotFound(new { message = "Quotation estimate not found." });
            }
            return quotation;
        }

        [HttpPost]
        public async Task<ActionResult<Quotation>> CreateQuotation([FromBody] QuotationDto dto)
        {
            if (string.IsNullOrWhiteSpace(dto.QuotationNumber) || (dto.CustomerId <= 0))
            {
                return BadRequest(new { message = "Quotation Number and Customer ID are required." });
            }

            // Verify unique estimate number
            bool exists = await _context.Quotations.AnyAsync(q => q.QuotationNumber == dto.QuotationNumber);
            if (exists)
            {
                return BadRequest(new { message = $"Quotation number '{dto.QuotationNumber}' is already registered." });
            }

            var quotation = new Quotation
            {
                
                QuotationNumber = dto.QuotationNumber.Trim(),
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
                Currency = dto.Currency,
                QuotationDate = dto.QuotationDate,
                ExpiryDate = dto.ExpiryDate,
                SubTotal = dto.SubTotal,
                DiscountAmount = dto.DiscountAmount,
                GstAmount = dto.GstAmount,
                ShippingCharges = dto.ShippingCharges,
                RoundOff = dto.RoundOff,
                GrandTotal = dto.GrandTotal,
                Status = dto.Status,
                Notes = dto.Notes,
                CreatedAt = DateTime.UtcNow
            };

            foreach (var itemDto in dto.Items)
            {
                quotation.Items.Add(new QuotationItem
                {
                    
                    QuotationId = quotation.Id,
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

            _context.Quotations.Add(quotation);
            await _context.SaveChangesAsync();

            return CreatedAtAction(nameof(GetQuotation), new { id = quotation.Id }, quotation);
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateQuotation(int id, [FromBody] QuotationDto dto)
        {
            var quotation = await _context.Quotations
                .Include(q => q.Items)
                .FirstOrDefaultAsync(q => q.Id == id || q.QuotationNumber == dto.QuotationNumber);

            if (quotation == null)
            {
                return NotFound(new { message = "Quotation not found." });
            }

            // Update main properties
            quotation.CustomerId = dto.CustomerId;
            quotation.CustomerName = dto.CustomerName;
            quotation.CustomerGSTIN = dto.CustomerGSTIN;
            quotation.CustomerState = dto.CustomerState;
            quotation.CustomerEmail = dto.CustomerEmail;
            quotation.CustomerAddress = dto.CustomerAddress;
            quotation.CustomerCity = dto.CustomerCity;
            quotation.CustomerPhone = dto.CustomerPhone;
            quotation.ContactPerson = dto.ContactPerson;
            quotation.ShippingAddress = dto.ShippingAddress;
            quotation.SalesPerson = dto.SalesPerson;
            quotation.Currency = dto.Currency;
            quotation.QuotationDate = dto.QuotationDate;
            quotation.ExpiryDate = dto.ExpiryDate;
            quotation.SubTotal = dto.SubTotal;
            quotation.DiscountAmount = dto.DiscountAmount;
            quotation.GstAmount = dto.GstAmount;
            quotation.ShippingCharges = dto.ShippingCharges;
            quotation.RoundOff = dto.RoundOff;
            quotation.GrandTotal = dto.GrandTotal;
            quotation.Status = dto.Status;
            quotation.Notes = dto.Notes;

            // Clear old items and rebuild
            _context.QuotationItems.RemoveRange(quotation.Items);
            
            foreach (var itemDto in dto.Items)
            {
                _context.QuotationItems.Add(new QuotationItem
                {
                    
                    QuotationId = quotation.Id,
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

            await _context.SaveChangesAsync();
            return Ok(quotation);
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteQuotation(int id)
        {
            var quotation = await _context.Quotations.FindAsync(id);
            if (quotation == null)
            {
                return NotFound(new { message = "Quotation not found." });
            }

            _context.Quotations.Remove(quotation);
            await _context.SaveChangesAsync();

            return Ok(new { message = "Quotation estimate deleted successfully." });
        }
    }
}







