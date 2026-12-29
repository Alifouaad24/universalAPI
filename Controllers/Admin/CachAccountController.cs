using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Universal_server.Data;
using Universal_server.Models;

namespace Universal_server.Controllers.Admin
{
    [Route("api/[controller]")]
    [ApiController]
    public class CachAccountController : ControllerBase
    {
        private readonly UniversalDbContext _db;

        public CachAccountController(UniversalDbContext db)
        {
            _db = db;
        }

        // GET: api/CachAccount
        // GET: api/CachAccount?businessId=1
        [HttpGet]
        public async Task<ActionResult<List<CashAccountDto>>> GetAll([FromQuery] int? businessId)
        {
            var query = _db.Set<CashAccount>().AsNoTracking();

            if (businessId.HasValue)
                query = query.Where(c => c.Business_id == businessId.Value);

            var accounts = await query
                .OrderBy(c => c.CashAccountId)
                .Select(c => new CashAccountDto
                {
                    CashAccountId = c.CashAccountId,
                    CashAccountName = c.CashAccountName,
                    Business_id = c.Business_id
                })
                .ToListAsync();

            return Ok(accounts);
        }

        // GET: api/CachAccount/5
        [HttpGet("{id:int}")]
        public async Task<ActionResult<CashAccountDto>> GetById(int id)
        {
            var account = await _db.Set<CashAccount>()
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.CashAccountId == id);

            if (account == null)
                return NotFound(new { message = "الحساب النقدي غير موجود" });

            return Ok(ToDto(account));
        }

        // POST: api/CachAccount
        [HttpPost]
        public async Task<ActionResult<CashAccountDto>> Create([FromBody] SaveCashAccountDto dto)
        {
            if (!await BusinessExists(dto.Business_id))
                return BadRequest(new { message = "النشاط التجاري غير موجود" });

            var account = new CashAccount
            {
                CashAccountName = dto.CashAccountName.Trim(),
                Business_id = dto.Business_id
            };

            _db.Set<CashAccount>().Add(account);
            await _db.SaveChangesAsync();

            return CreatedAtAction(nameof(GetById), new { id = account.CashAccountId }, ToDto(account));
        }

        // PUT: api/CachAccount/5
        [HttpPut("{id:int}")]
        public async Task<ActionResult<CashAccountDto>> Update(int id, [FromBody] SaveCashAccountDto dto)
        {
            var account = await _db.Set<CashAccount>().FindAsync(id);

            if (account == null)
                return NotFound(new { message = "الحساب النقدي غير موجود" });

            if (!await BusinessExists(dto.Business_id))
                return BadRequest(new { message = "النشاط التجاري غير موجود" });

            account.CashAccountName = dto.CashAccountName.Trim();
            account.Business_id = dto.Business_id;

            await _db.SaveChangesAsync();

            return Ok(ToDto(account));
        }

        // DELETE: api/CachAccount/5
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            var account = await _db.Set<CashAccount>().FindAsync(id);

            if (account == null)
                return NotFound(new { message = "الحساب النقدي غير موجود" });

            _db.Set<CashAccount>().Remove(account);

            try
            {
                await _db.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                return Conflict(new { message = "تعذر حذف الحساب، قد يكون مرتبطًا ببيانات أخرى" });
            }

            return NoContent();
        }

        // Business_id اختياري، لذلك القيمة null مقبولة
        private async Task<bool> BusinessExists(int? businessId)
        {
            return businessId == null
                || await _db.Set<Business>().FindAsync(businessId.Value) != null;
        }

        private static CashAccountDto ToDto(CashAccount account) => new()
        {
            CashAccountId = account.CashAccountId,
            CashAccountName = account.CashAccountName,
            Business_id = account.Business_id
        };
    }

    // يمكنك نقل هذه الكلاسات إلى مجلد DTOs
    public class SaveCashAccountDto
    {
        [Required(ErrorMessage = "اسم الحساب مطلوب")]
        public string CashAccountName { get; set; } = string.Empty;

        public int? Business_id { get; set; }
    }

    public class CashAccountDto
    {
        public int CashAccountId { get; set; }
        public string CashAccountName { get; set; } = string.Empty;
        public int? Business_id { get; set; }
    }
}