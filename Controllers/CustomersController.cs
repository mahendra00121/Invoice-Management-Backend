using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using InvoiceManagement.API.Data;
using InvoiceManagement.API.Models;

namespace InvoiceManagement.API.Controllers
{
    [ApiController]
    [Route("api/customers")]
    [Authorize] // Protected endpoint requiring valid JWT security token
    public class CustomersController : ControllerBase
    {
        private readonly InvoiceDbContext _context;

        public class CustomerDto
        {
            public string CompanyName { get; set; } = string.Empty;
            public string ContactPerson { get; set; } = string.Empty;
            public string Phone { get; set; } = string.Empty;
            public string Email { get; set; } = string.Empty;
            public string GstNumber { get; set; } = string.Empty;
            public string Address { get; set; } = string.Empty;
            public string City { get; set; } = string.Empty;
            public string State { get; set; } = string.Empty;
            public string Pincode { get; set; } = string.Empty;
        }

        public CustomersController(InvoiceDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<Customer>>> GetCustomers()
        {
            return await _context.Customers.ToListAsync();
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<Customer>> GetCustomer(int id)
        {
            var customer = await _context.Customers.FindAsync(id);
            if (customer == null)
            {
                return NotFound(new { message = "Customer not found." });
            }
            return customer;
        }

        [HttpPost]
        public async Task<ActionResult<Customer>> CreateCustomer([FromBody] CustomerDto dto)
        {
            try {
                if (string.IsNullOrWhiteSpace(dto.CompanyName))
                {
                    return BadRequest(new { message = "Company Name is required." });
                }

                var customer = new Customer
                {
                    CompanyName = dto.CompanyName?.Trim() ?? "",
                    ContactPerson = dto.ContactPerson?.Trim() ?? "",
                    Phone = dto.Phone?.Trim() ?? "",
                    Email = dto.Email?.Trim().ToLower() ?? "",
                    GstNumber = dto.GstNumber?.Trim().ToUpper() ?? "",
                    Address = dto.Address?.Trim() ?? "",
                    City = dto.City?.Trim() ?? "",
                    State = dto.State?.Trim() ?? "",
                    Pincode = dto.Pincode?.Trim() ?? "",
                    CreatedAt = DateTime.UtcNow
                };

                _context.Customers.Add(customer);
                await _context.SaveChangesAsync();

                return Ok(customer);
            } catch (Exception ex) {
                var errorMessage = ex.Message;
                if (ex.InnerException != null) {
                    errorMessage += " | Inner: " + ex.InnerException.Message;
                }
                return StatusCode(500, new { message = errorMessage, detail = ex.ToString() });
            }
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateCustomer(int id, [FromBody] CustomerDto dto)
        {
            var customer = await _context.Customers.FindAsync(id);
            if (customer == null)
            {
                return NotFound(new { message = "Customer not found." });
            }

            if (string.IsNullOrWhiteSpace(dto.CompanyName))
            {
                return BadRequest(new { message = "Company Name is required." });
            }

            customer.CompanyName = dto.CompanyName.Trim();
            customer.ContactPerson = dto.ContactPerson?.Trim() ?? "";
            customer.Phone = dto.Phone?.Trim() ?? "";
            customer.Email = dto.Email?.Trim().ToLower() ?? "";
            customer.GstNumber = dto.GstNumber?.Trim().ToUpper() ?? "";
            customer.Address = dto.Address?.Trim() ?? "";
            customer.City = dto.City?.Trim() ?? "";
            customer.State = dto.State?.Trim() ?? "";
            customer.Pincode = dto.Pincode?.Trim() ?? "";

            await _context.SaveChangesAsync();
            return Ok(customer);
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteCustomer(int id)
        {
            var customer = await _context.Customers.FindAsync(id);
            if (customer == null)
            {
                return NotFound(new { message = "Customer not found." });
            }

            _context.Customers.Remove(customer);
            await _context.SaveChangesAsync();

            return Ok(new { message = "Customer deleted successfully." });
        }
    }
}
