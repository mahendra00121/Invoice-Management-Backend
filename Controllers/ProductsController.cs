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
    [Route("api/products")]
    [Authorize] // Protected endpoint requiring valid JWT security token
    public class ProductsController : ControllerBase
    {
        private readonly InvoiceDbContext _context;

        public class ProductDto
        {
            public string ProductName { get; set; } = string.Empty;
            public string CategoryName { get; set; } = string.Empty;
            public string HsnCode { get; set; } = string.Empty;
            public double UnitPrice { get; set; }
            public int GstPercent { get; set; } = 18;
            public string Barcode { get; set; } = string.Empty;
            public int StockQuantity { get; set; } = 0;
            public string Unit { get; set; } = "Pcs";
            public string Description { get; set; } = string.Empty;
        }

        public ProductsController(InvoiceDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<Product>>> GetProducts()
        {
            return await _context.Products.ToListAsync();
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<Product>> GetProduct(int id)
        {
            var product = await _context.Products.FindAsync(id);
            if (product == null)
            {
                return NotFound(new { message = "Product not found." });
            }
            return product;
        }

        [HttpPost]
        public async Task<ActionResult<Product>> CreateProduct([FromBody] ProductDto dto)
        {
            if (string.IsNullOrWhiteSpace(dto.ProductName) || string.IsNullOrWhiteSpace(dto.HsnCode))
            {
                return BadRequest(new { message = "Product Name and HSN/SAC Code are required." });
            }

            var product = new Product
            {
                
                ProductName = dto.ProductName.Trim(),
                CategoryName = dto.CategoryName,
                HsnCode = dto.HsnCode.Trim().ToUpper(),
                UnitPrice = dto.UnitPrice,
                GstPercent = dto.GstPercent,
                Barcode = dto.Barcode?.Trim() ?? "",
                StockQuantity = dto.StockQuantity,
                Unit = dto.Unit.Trim(),
                Description = dto.Description.Trim(),
                CreatedAt = DateTime.UtcNow
            };

            _context.Products.Add(product);
            await _context.SaveChangesAsync();

            return CreatedAtAction(nameof(GetProduct), new { id = product.Id }, product);
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateProduct(int id, [FromBody] ProductDto dto)
        {
            var product = await _context.Products.FindAsync(id);
            if (product == null)
            {
                return NotFound(new { message = "Product not found." });
            }

            if (string.IsNullOrWhiteSpace(dto.ProductName) || string.IsNullOrWhiteSpace(dto.HsnCode))
            {
                return BadRequest(new { message = "Product Name and HSN/SAC Code are required." });
            }

            product.ProductName = dto.ProductName.Trim();
            product.CategoryName = dto.CategoryName;
            product.HsnCode = dto.HsnCode.Trim().ToUpper();
            product.UnitPrice = dto.UnitPrice;
            product.GstPercent = dto.GstPercent;
            product.Barcode = dto.Barcode?.Trim() ?? "";
            product.StockQuantity = dto.StockQuantity;
            product.Unit = dto.Unit.Trim();
            product.Description = dto.Description.Trim();

            await _context.SaveChangesAsync();
            return Ok(product);
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteProduct(int id)
        {
            var product = await _context.Products.FindAsync(id);
            if (product == null)
            {
                return NotFound(new { message = "Product not found." });
            }

            _context.Products.Remove(product);
            await _context.SaveChangesAsync();

            return Ok(new { message = "Product deleted successfully." });
        }
    }
}
