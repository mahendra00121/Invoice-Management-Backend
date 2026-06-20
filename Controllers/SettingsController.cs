using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using InvoiceManagement.API.Data;
using InvoiceManagement.API.Models;

namespace InvoiceManagement.API.Controllers
{
    [ApiController]
    [Route("api/settings")]
    [Authorize]
    public class SettingsController : ControllerBase
    {
        private readonly InvoiceDbContext _context;

        public SettingsController(InvoiceDbContext context)
        {
            _context = context;
        }

        [HttpGet("test")]
        [AllowAnonymous]
        public async Task<IActionResult> TestError()
        {
            try {
                var setting = await _context.Settings.FirstOrDefaultAsync();
                return Ok(setting);
            } catch (Exception ex) {
                return StatusCode(500, ex.Message + " | " + ex.InnerException?.Message);
            }
        }

        [HttpGet]
        public async Task<ActionResult<Setting>> GetSettings()
        {
            // Database schema is already updated for these columns. No need to run ALTER TABLE anymore.

            var setting = await _context.Settings.FirstOrDefaultAsync();
            if (setting == null)
            {
                setting = new Setting();
                _context.Settings.Add(setting);
                await _context.SaveChangesAsync();
            }
            return Ok(setting);
        }

        [HttpPut]
        public async Task<IActionResult> UpdateSettings([FromBody] Setting updatedSettings)
        {
            var setting = await _context.Settings.FirstOrDefaultAsync();
            if (setting == null)
            {
                setting = new Setting();
                _context.Settings.Add(setting);
            }

            setting.CompanyName = updatedSettings.CompanyName ?? "";
            setting.TaxId = updatedSettings.TaxId ?? "";
            setting.Address = updatedSettings.Address ?? "";
            setting.ContactEmail = updatedSettings.ContactEmail ?? "";
            setting.Currency = updatedSettings.Currency ?? "";
            setting.InvoicePrefix = updatedSettings.InvoicePrefix ?? "";
            setting.PaymentTerms = updatedSettings.PaymentTerms ?? "";
            setting.CompanyLogo = updatedSettings.CompanyLogo ?? "";
            setting.BankName = updatedSettings.BankName ?? "";
            setting.BankAccountNumber = updatedSettings.BankAccountNumber ?? "";
            setting.BankIfscCode = updatedSettings.BankIfscCode ?? "";
            setting.UpiId = updatedSettings.UpiId ?? "";
            setting.AuthorizedSignature = updatedSettings.AuthorizedSignature ?? "";

            await _context.SaveChangesAsync();
            return Ok(setting);
        }
    }
}
