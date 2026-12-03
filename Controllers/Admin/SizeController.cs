using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Universal_server.Data;

namespace Universal_server.Controllers.Admin
{
    [Route("api/[controller]")]
    [ApiController]
    public class SizeController : ControllerBase
    {
        UniversalDbContext db;
        public SizeController(UniversalDbContext db)
        {
            this.db = db;
        }

        [HttpGet]
        public async Task<IActionResult> GetAllData()
        {
            var data = await db.Sizes.ToListAsync();
            return Ok(data);
        }

        [HttpPost]
        public async Task<IActionResult> AddNewSize(string size, int categoryId)
        {
            var checkSize = await db.Sizes
                .Where(s => s.Description.Trim().ToLower() == size.Trim().ToLower())
                .Where(s => s.Category_id == categoryId)
                .FirstOrDefaultAsync();

            if (checkSize != null)
                return Ok(checkSize);

            var newSize = new Universal_server.Models.Size
            {
                Description = size.Trim(),
                Category_id = categoryId
            };

            await db.Sizes.AddAsync(newSize);
            await db.SaveChangesAsync();

            return Ok(newSize);
        }

    }
}
