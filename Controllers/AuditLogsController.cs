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
    [Route("api/audit-logs")]
    [Authorize]
    public class AuditLogsController : ControllerBase
    {
        private readonly InvoiceDbContext _context;

        public AuditLogsController(InvoiceDbContext context)
        {
            _context = context;
        }

        // GET: api/audit-logs
        [HttpGet]
        public async Task<ActionResult<IEnumerable<AuditLog>>> GetLogs()
        {
            return await _context.AuditLogs
                .OrderByDescending(a => a.Timestamp)
                .Take(100) // limit to recent 100 for performance
                .ToListAsync();
        }

        // POST: api/audit-logs
        [HttpPost]
        public async Task<ActionResult<AuditLog>> CreateLog([FromBody] AuditLog log)
        {
            log.Timestamp = DateTime.UtcNow;
            
            _context.AuditLogs.Add(log);
            await _context.SaveChangesAsync();

            return Ok(log);
        }
    }
}
