using System.Linq.Expressions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Universal_server.Data;
using Universal_server.Models;

namespace Universal_server.Controllers.Admin
{
    [Route("api/[controller]")]
    [ApiController]
    public class FinancialController : ControllerBase
    {
        private readonly UniversalDbContext _context;
        public FinancialController(UniversalDbContext context) => _context = context;

        // ==================== البنود المالية ====================

        [HttpGet("GetClauses")]
        public async Task<IActionResult> GetClauses(int? serviceId) =>
            Ok(await _context.FinancialClauses
                .Where(c => serviceId == null || c.Service_id == serviceId)
                .Select(c => new { c.FinancialClauseId, c.description, c.Service_id })
                .ToListAsync());

        [HttpGet("GetClause/{id}")]
        public async Task<IActionResult> GetClause(int id)
        {
            var clause = await _context.FinancialClauses
                .Where(c => c.FinancialClauseId == id)
                .Select(c => new { c.FinancialClauseId, c.description, c.Service_id })
                .FirstOrDefaultAsync();
            return clause == null ? NotFound("Clause not found.") : Ok(clause);
        }

        [HttpPost("AddClause")]
        public async Task<IActionResult> AddClause(FinancialClauseDto dto)
        {
            var clause = new FinancialClause();
            var error = await FillClause(clause, dto);
            if (error != null) return BadRequest(error);

            _context.FinancialClauses.Add(clause);
            await _context.SaveChangesAsync();
            return Ok(clause.FinancialClauseId);
        }

        [HttpPut("EditClause/{id}")]
        public async Task<IActionResult> EditClause(int id, FinancialClauseDto dto)
        {
            var clause = await _context.FinancialClauses.FindAsync(id);
            if (clause == null) return NotFound("Clause not found.");

            var error = await FillClause(clause, dto);
            if (error != null) return BadRequest(error);

            await _context.SaveChangesAsync();
            return Ok();
        }

        [HttpDelete("DeleteClause/{id}")]
        public async Task<IActionResult> DeleteClause(int id)
        {
            var clause = await _context.FinancialClauses.FindAsync(id);
            if (clause == null) return NotFound("Clause not found.");

            // ممنوع حذف بند عليه حركات
            if (await _context.FinancialBoxes.AnyAsync(b => b.FinancialClauseId == id))
                return BadRequest("This clause is used in the financial box.");

            _context.FinancialClauses.Remove(clause);
            await _context.SaveChangesAsync();
            return Ok();
        }

        // ==================== الصندوق المالي ====================

        private static readonly Expression<Func<FinancialBox, object>> BoxView = b => new
        {
            b.FinancialBoxId,
            b.FinancialClauseId,
            Clause = b.FinancialClause!.description,
            b.Business_id,
            b.GlobalOrderId,
            b.UnitId,
            b.Quantity,
            b.Amount,
            b.CurrencyId,
            b.TransactionType,
            b.Details,
            b.CreatedAt,
            b.UpdatedAt
        };

        // حركات الشركة، مع فلتر اختياري للطلب والتاريخ
        [HttpGet("GetBoxes/{businessId}")]
        public async Task<IActionResult> GetBoxes(
            int businessId, int? globalOrderId, DateTime? from, DateTime? to)
        {
            var query = _context.FinancialBoxes.Include(b => b.CashAccount).Where(b => b.Business_id == businessId);

            if (globalOrderId != null)
                query = query.Where(b => b.GlobalOrderId == globalOrderId);
            if (from != null)
            {
                var start = from.Value.Date;
                query = query.Where(b => b.CreatedAt >= start);
            }
            if (to != null)
            {
                var end = to.Value.Date.AddDays(1);
                query = query.Where(b => b.CreatedAt < end);
            }

            var totals = await query
                .GroupBy(b => new { b.CurrencyId, b.TransactionType })
                .Select(g => new
                {
                    g.Key.CurrencyId,
                    g.Key.TransactionType,
                    Total = g.Sum(b => b.Amount)
                })
                .ToListAsync();

            var entries = await query
                .OrderByDescending(b => b.CreatedAt)
                .Select(BoxView)
                .ToListAsync();

            return Ok(new { entries, totals });
        }

        [HttpGet("GetBox/{id}")]
        public async Task<IActionResult> GetBox(int id)
        {
            var box = await _context.FinancialBoxes
                .Where(b => b.FinancialBoxId == id)
                .Select(BoxView)
                .FirstOrDefaultAsync();
            return box == null ? NotFound("Entry not found.") : Ok(box);
        }

        [HttpPost("AddBox")]
        public async Task<IActionResult> AddBox(FinancialBoxDto dto)
        {
            var box = new FinancialBox { CreatedAt = DateTime.Now };
            var error = await FillBox(box, dto);
            if (error != null) return BadRequest(error);

            _context.FinancialBoxes.Add(box);
            await _context.SaveChangesAsync();
            return Ok(new { box.FinancialBoxId, box.Amount });
        }

        [HttpPut("EditBox/{id}")]
        public async Task<IActionResult> EditBox(int id, FinancialBoxDto dto)
        {
            var box = await _context.FinancialBoxes.FindAsync(id);
            if (box == null) return NotFound("Entry not found.");

            var error = await FillBox(box, dto);
            if (error != null) return BadRequest(error);

            await _context.SaveChangesAsync();
            return Ok(new { box.FinancialBoxId, box.Amount });
        }

        [HttpDelete("DeleteBox/{id}")]
        public async Task<IActionResult> DeleteBox(int id)
        {
            var box = await _context.FinancialBoxes.FindAsync(id);
            if (box == null) return NotFound("Entry not found.");

            _context.FinancialBoxes.Remove(box);
            await _context.SaveChangesAsync();
            return Ok();
        }

        // ==================== دوال مساعدة ====================

        private async Task<bool> Exists<T>(int? id) where T : class =>
            id == null || await _context.FindAsync<T>(id.Value) != null;

        private async Task<string?> FillClause(FinancialClause clause, FinancialClauseDto dto)
        {
            if (string.IsNullOrWhiteSpace(dto.Description)) return "Description is required.";
            if (!await Exists<Service>(dto.Service_id)) return "Service not found.";

            clause.description = dto.Description;
            clause.Service_id = dto.Service_id;
            return null;
        }

        private async Task<string?> FillBox(FinancialBox box, FinancialBoxDto dto)
        {
            if (!await Exists<FinancialClause>(dto.FinancialClauseId)) return "Clause not found.";
            if (!await Exists<Business>(dto.Business_id)) return "Business not found.";
            if (!await Exists<GlobalOrder>(dto.GlobalOrderId)) return "Order not found.";
            if (!await Exists<Unit>(dto.UnitId)) return "Unit not found.";
            if (!await Exists<Currency>(dto.CurrencyId)) return "Currency not found.";
            if (!await Exists<CashAccount>(dto.CachAccountId)) return "CachAccount not found.";

            if (!Enum.IsDefined(dto.TransactionType))
                return "TransactionType must be 1 (cost) or 2 (sale).";
            if (dto.Quantity <= 0) return "Quantity must be greater than zero.";
            if (dto.UnitPrice != null && dto.Quantity == null)
                return "Quantity is required with UnitPrice.";

            // إذا في سعر وحدة: الكمية × السعر، وإلا المبلغ المُدخل
            var amount = dto.UnitPrice != null ? dto.Quantity * dto.UnitPrice : dto.Amount;
            if (amount == null) return "Amount or UnitPrice is required.";
            if (amount < 0) return "Amount cannot be negative.";

            box.FinancialClauseId = dto.FinancialClauseId;
            box.Business_id = dto.Business_id;
            box.GlobalOrderId = dto.GlobalOrderId;
            box.UnitId = dto.UnitId;
            box.Quantity = dto.Quantity;
            box.CurrencyId = dto.CurrencyId;
            box.Amount = amount.Value;
            box.TransactionType = dto.TransactionType;
            box.Details = dto.Details;
            box.CashAccountId = dto.CachAccountId;
            box.UpdatedAt = DateTime.Now;
            return null;
        }
    }

    public class FinancialClauseDto
    {
        public string Description { get; set; } = "";
        public int? Service_id { get; set; }
    }

    public class FinancialBoxDto
    {
        public int FinancialClauseId { get; set; }
        public int Business_id { get; set; }
        public int? GlobalOrderId { get; set; }
        public int? UnitId { get; set; }
        public int? CachAccountId { get; set; }
        public decimal? Quantity { get; set; }
        public decimal? UnitPrice { get; set; }
        public decimal? Amount { get; set; }
        public int CurrencyId { get; set; }
        public TransactionType TransactionType { get; set; }
        public string? Details { get; set; }
    }
}