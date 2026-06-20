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
    [Route("api/reports")]
    [Authorize]
    public class ReportsController : ControllerBase
    {
        private readonly InvoiceDbContext _context;

        public ReportsController(InvoiceDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> GetReport([FromQuery] string type, [FromQuery] string startDate, [FromQuery] string endDate, [FromQuery] int page = 1, [FromQuery] int pageSize = 50)
        {
            try
            {
                if (!DateTime.TryParse(startDate, out var start) || !DateTime.TryParse(endDate, out var end))
                {
                    return BadRequest(new { message = "Invalid date range." });
                }

                // Adjust end date to include the full day
                end = end.Date.AddDays(1).AddTicks(-1);
                start = start.Date;

                if (type == "SALES_SUMMARY")
                {
                    var baseQuery = _context.Invoices.Where(i => i.CreatedAt >= start && i.CreatedAt <= end);
                    var totalItems = await baseQuery.CountAsync();

                    var query = await baseQuery
                        .OrderByDescending(i => i.CreatedAt)
                        .Skip((page - 1) * pageSize)
                        .Take(pageSize)
                        .ToListAsync();

                    var customerIdsStr = query.Select(q => q.CustomerId).Distinct().ToList();
                    var customerIds = customerIdsStr.Select(id => int.TryParse(id.ToString(), out int result) ? result : 0).Where(x => x > 0).ToList();
                    var customers = await _context.Customers
                        .Where(c => customerIds.Contains(c.Id))
                        .ToDictionaryAsync(c => c.Id.ToString(), c => c.CompanyName);

                    var result = query.Select(inv => new {
                        date = inv.CreatedAt,
                        reference = inv.InvoiceNumber,
                        entity = customers.ContainsKey(inv.CustomerId.ToString()) ? customers[inv.CustomerId.ToString()] : inv.ContactPerson,
                        amount = inv.GrandTotal,
                        status = "Generated"
                    });

                    return Ok(new { data = result, pagination = new { page, pageSize, totalItems, totalPages = (int)Math.Ceiling((double)totalItems / pageSize) } });
                }
                else if (type == "PAYMENT_COLLECTIONS")
                {
                    var baseQuery = _context.Payments.Where(p => p.CreatedAt >= start && p.CreatedAt <= end);
                    var totalItems = await baseQuery.CountAsync();

                    var query = await baseQuery
                        .OrderByDescending(p => p.CreatedAt)
                        .Skip((page - 1) * pageSize)
                        .Take(pageSize)
                        .ToListAsync();

                    var invoiceIds = query.Select(p => p.InvoiceId).Distinct().ToList();
                    var invoices = await _context.Invoices
                        .Where(i => invoiceIds.Contains(i.Id))
                        .ToDictionaryAsync(i => i.Id, i => i.ContactPerson);

                    var result = query.Select(pyt => new {
                        date = pyt.CreatedAt,
                        reference = !string.IsNullOrEmpty(pyt.PaymentNumber) ? pyt.PaymentNumber : pyt.TransactionRef,
                        entity = invoices.ContainsKey(pyt.InvoiceId) ? invoices[pyt.InvoiceId] : "Unknown",
                        amount = pyt.Amount,
                        status = pyt.PaymentMode ?? "Received"
                    });

                    return Ok(new { data = result, pagination = new { page, pageSize, totalItems, totalPages = (int)Math.Ceiling((double)totalItems / pageSize) } });
                }
                else if (type == "OUTSTANDING_INVOICES")
                {
                    var invoices = await _context.Invoices
                        .Where(i => i.CreatedAt >= start && i.CreatedAt <= end)
                        .OrderByDescending(i => i.CreatedAt)
                        .ToListAsync();

                    var invoiceIds = invoices.Select(i => i.Id).ToList();
                    var payments = await _context.Payments.Where(p => invoiceIds.Contains(p.InvoiceId)).ToListAsync();
                    var paymentSums = payments.GroupBy(p => p.InvoiceId).ToDictionary(g => g.Key, g => g.Sum(p => p.Amount));

                    var customerIdsStr = invoices.Select(q => q.CustomerId).Distinct().ToList();
                    var customerIds = customerIdsStr.Select(id => int.TryParse(id.ToString(), out int result) ? result : 0).Where(x => x > 0).ToList();
                    var customers = await _context.Customers
                        .Where(c => customerIds.Contains(c.Id))
                        .ToDictionaryAsync(c => c.Id.ToString(), c => c.CompanyName);

                    var allFiltered = invoices.Select(inv => {
                        var total = inv.GrandTotal;
                        var paid = paymentSums.ContainsKey(inv.Id) ? paymentSums[inv.Id] : 0;
                        var balance = total - paid;
                        return new { inv, balance, entity = customers.ContainsKey(inv.CustomerId.ToString()) ? customers[inv.CustomerId.ToString()] : inv.ContactPerson };
                    }).Where(x => x.balance > 1).ToList();

                    var totalItems = allFiltered.Count;
                    var pagedResult = allFiltered
                        .Skip((page - 1) * pageSize)
                        .Take(pageSize)
                        .Select(x => new {
                            date = x.inv.CreatedAt,
                            reference = x.inv.InvoiceNumber,
                            entity = x.entity,
                            amount = x.balance,
                            status = "Pending"
                        });

                    return Ok(new { data = pagedResult, pagination = new { page, pageSize, totalItems, totalPages = (int)Math.Ceiling((double)totalItems / pageSize) } });
                }

                return BadRequest(new { message = "Invalid report type." });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = ex.Message, innerException = ex.InnerException?.Message, stackTrace = ex.StackTrace });
            }
        }
    }
}
