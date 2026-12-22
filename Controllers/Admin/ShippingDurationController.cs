using AinAlfahd.Data;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Universal_server.Data;

namespace Universal_server.Controllers.Admin
{
    [Route("api/[controller]")]
    [ApiController]
    public class ShippingDurationController : ControllerBase
    {
        UniversalDbContext dBContext;
        public ShippingDurationController(UniversalDbContext dBContext)
        {
            this.dBContext = dBContext;
        }

        [HttpGet("{shippId}/{ShippingDate}")]
        public async Task<IActionResult> GetPeriodArrive(int shippId, string ShippingDate)
        {
            var shippType = await dBContext.ShippingTypes.FindAsync(shippId);

            var arriveDate = DateOnly.FromDateTime(Convert.ToDateTime(ShippingDate));

            var startRange = arriveDate.AddDays(shippType.StartRange ?? 0);
            var endRange = arriveDate.AddDays(shippType.EndRange ?? 0);

            return Ok(new
            {
                start = startRange,
                end = endRange
            });
        }
    }
}
