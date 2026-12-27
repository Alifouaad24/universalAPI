using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Universal_server.Data;
using Universal_server.Models;
using Universal_server.Models.Helper_models;

namespace Universal_server.Controllers.Admin
{
    [Route("api/[controller]")]
    [ApiController]
    public class ShippingTaarefController : ControllerBase
    {
        private UniversalDbContext context;

        public ShippingTaarefController(UniversalDbContext context)
        {
            this.context = context;
        }


        [HttpGet("GetAllTaarefs/{businessId}")]
        public async Task<IActionResult> GetAllTaarefs(int businessId)
        {
            var shippingTaarefs = await context.Taarefs
                .Include(t => t.Platform)
                .Include(bpc => bpc.Platform)
                .Include(bpc => bpc.Business)
                .Include(bpc => bpc.Business)
                .Include(bpc => bpc.Service)
                .Include(bpc => bpc.Currency)
                //.Include(t => t.TariffDetails).ThenInclude(td => td.Currency)
                //.Include(t => t.TariffDetails).ThenInclude(td => td.ShippingList).ThenInclude(sl =>sl.FromCountry)
                //.Include(t => t.TariffDetails).ThenInclude(td => td.ShippingList).ThenInclude(sl =>sl.ToCountry)
                //.Include(t => t.TariffDetails).ThenInclude(td => td.ShippingList).ThenInclude(sl =>sl.ShippingType)
                //.Include(t => t.TariffDetails).ThenInclude(td => td.Currency)
                .Where(t => t.IsActive)
                .Where(t => t.Business_id == businessId)
                .ToListAsync();

            return Ok(shippingTaarefs);
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetAllTaarefById(int id)
        {
            var shippingTaarefs = await context.Taarefs
                .Include(bpc => bpc.Platform)
                .Include(bpc => bpc.Business)
                .Include(bpc => bpc.Service)
                .Include(bpc => bpc.Currency)
                .Include(bpc => bpc.GlobalCustomer)
                .Where(bpc => bpc.IsActive == true)
                .Where(bpc => bpc.TaarefId == id)
                .FirstOrDefaultAsync();
            return Ok(shippingTaarefs);
        }


        [HttpPost]
        public async Task<IActionResult> AddTaaref([FromBody] TaareffDto model)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            var tariff = new Taaref
            {
                IsActive = model.IsActive,
                Platform_id = model.PlatformId,
                TariffType = model.TariffType,
                Business_id = model.BusinessId,
                Description = model.Description,
                GlobalCustomerId = model.CustomerId,
                Service_id = model.ServiceId,
                CurrencyId = model.CurrencyId,
                Tarrif = model.Tarrif
            };

            await context.Taarefs.AddAsync(tariff);
            await context.SaveChangesAsync();

            return Ok(tariff);

        }

        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateTaaref(int id, [FromBody] TaareffDto model)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            var tariff = await context.Taarefs
                .FirstOrDefaultAsync(t => t.TaarefId == id);

            if (tariff == null)
                return NotFound(new { message = "التعرفة غير موجودة" });

            tariff.IsActive = model.IsActive;
            tariff.Platform_id = model.PlatformId;
            tariff.TariffType = model.TariffType;
            tariff.Business_id = model.BusinessId;
            tariff.Description = model.Description;
            tariff.GlobalCustomerId = model.CustomerId;
            tariff.Service_id = model.ServiceId;
            tariff.CurrencyId = model.CurrencyId;
            tariff.Tarrif = model.Tarrif;

            await context.SaveChangesAsync();

            return Ok(tariff);
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteTaaref(int id)
        {
            var tariff = await context.Taarefs
                .FirstOrDefaultAsync(t => t.TaarefId == id && t.IsActive);

            if (tariff == null)
                return NotFound(new { message = "التعرفة غير موجودة" });

            // حذف منطقي
            tariff.IsActive = false;
            await context.SaveChangesAsync();

            return Ok(new { message = "تم حذف التعرفة بنجاح" });
        }


    }
}
