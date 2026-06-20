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
    [Route("api/payments")]
    [Authorize] // Protected endpoint requiring valid JWT security token
    public class PaymentsController : ControllerBase
    {
        private readonly InvoiceDbContext _context;

        public class PaymentDto
        {
            public int? Id { get; set; }
            public string PaymentNumber { get; set; } = string.Empty;
            public int InvoiceId { get; set; }
            public string InvoiceNumber { get; set; } = string.Empty;
            public int CustomerId { get; set; }
            public string CustomerName { get; set; } = string.Empty;
            public double Amount { get; set; }
            public string PaymentDate { get; set; } = string.Empty;
            public string PaymentMode { get; set; } = string.Empty;
            public string TransactionRef { get; set; } = string.Empty;
            public string Notes { get; set; } = string.Empty;
            public string VisualSlipPath { get; set; } = string.Empty;
        }

        public PaymentsController(InvoiceDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<Payment>>> GetPayments()
        {
            return await _context.Payments
                .OrderByDescending(p => p.CreatedAt)
                .ToListAsync();
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<Payment>> GetPayment(int id)
        {
            var payment = await _context.Payments.FindAsync(id);
            if (payment == null)
            {
                return NotFound(new { message = "Payment record not found." });
            }
            return payment;
        }

        [HttpPost]
        public async Task<ActionResult<Payment>> CreatePayment([FromBody] PaymentDto dto)
        {
            if (string.IsNullOrWhiteSpace(dto.PaymentNumber) || (dto.InvoiceId <= 0))
            {
                return BadRequest(new { message = "Payment Number and Invoice ID are required." });
            }

            // Verify unique payment number
            bool exists = await _context.Payments.AnyAsync(p => p.PaymentNumber == dto.PaymentNumber);
            if (exists)
            {
                return BadRequest(new { message = $"Payment record '{dto.PaymentNumber}' is already registered." });
            }

            // Verify and retrieve corresponding Invoice parent
            var invoice = await _context.Invoices.FindAsync(dto.InvoiceId);
            if (invoice == null)
            {
                return NotFound(new { message = "Target Invoice to link payment to not found." });
            }

            var payment = new Payment
            {
                
                PaymentNumber = dto.PaymentNumber.Trim(),
                InvoiceId = dto.InvoiceId,
                InvoiceNumber = dto.InvoiceNumber,
                CustomerId = dto.CustomerId,
                CustomerName = dto.CustomerName,
                Amount = dto.Amount,
                PaymentDate = dto.PaymentDate,
                PaymentMode = dto.PaymentMode,
                TransactionRef = dto.TransactionRef.Trim(),
                Notes = dto.Notes.Trim(),
                VisualSlipPath = dto.VisualSlipPath,
                CreatedAt = DateTime.UtcNow
            };

            // Re-allocate paid amount and update parent invoice balances
            invoice.PaidAmount += dto.Amount;
            invoice.BalanceAmount = Math.Max(0.0, invoice.GrandTotal - invoice.PaidAmount);
            
            if (invoice.PaidAmount >= invoice.GrandTotal)
            {
                invoice.Status = "Paid";
                invoice.PaymentMode = dto.PaymentMode;
                invoice.TransactionRef = dto.TransactionRef;
            }
            else if (invoice.PaidAmount > 0)
            {
                invoice.Status = "Partial Paid";
                invoice.PaymentMode = dto.PaymentMode;
                invoice.TransactionRef = dto.TransactionRef;
            }

            _context.Payments.Add(payment);
            await _context.SaveChangesAsync();

            return CreatedAtAction(nameof(GetPayment), new { id = payment.Id }, payment);
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeletePayment(int id)
        {
            var payment = await _context.Payments.FindAsync(id);
            if (payment == null)
            {
                return NotFound(new { message = "Payment record not found." });
            }

            // Revert parent invoice payments ledger
            var invoice = await _context.Invoices.FindAsync(payment.InvoiceId);
            if (invoice != null)
            {
                invoice.PaidAmount = Math.Max(0.0, invoice.PaidAmount - payment.Amount);
                invoice.BalanceAmount = invoice.GrandTotal - invoice.PaidAmount;

                if (invoice.PaidAmount <= 0)
                {
                    invoice.Status = "Pending";
                    invoice.PaymentMode = "None";
                    invoice.TransactionRef = string.Empty;
                }
                else
                {
                    invoice.Status = "Partial Paid";
                }
            }

            _context.Payments.Remove(payment);
            await _context.SaveChangesAsync();

            return Ok(new { message = "Payment record deleted and invoice dues successfully adjusted." });
        }
    }
}
