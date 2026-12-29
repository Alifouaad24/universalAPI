using System.ComponentModel.DataAnnotations.Schema;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Universal_server.Data;
using Universal_server.Models;
using Universal_server.Migrations;
using System.Linq;

namespace Universal_server.Controllers.Admin
{
    [Route("api/[controller]")]
    [ApiController]
    public class CategoryController : ControllerBase
    {
        UniversalDbContext db;
        public CategoryController(UniversalDbContext db)
        {
            this.db = db;
        }



        [HttpGet]
        public async Task<IActionResult> GetAllCategories(int businessId)
        {
            var data = await db.Categories.Include(c => c.Business).ToListAsync();
            return Ok(data);
        }

        [HttpGet("{businessId}")]
        public async Task<IActionResult> GetBusinessCategories(int businessId)
        {
            var business = await db.Businesses.FindAsync(businessId);

            if (business == null) return NotFound("Business not found");

            if (business.Role.Contains("Manager"))
            {
                var allData = await db.BusinessCategories.Include(bc => bc.Category)
                    .OrderBy(c => c.Category.Name.ToLower()).ToListAsync();
                return Ok(allData);
            }

            var data = await db.BusinessCategories.Include(bc => bc.Category)
                .Where(c => c.BusinessId == businessId).OrderBy(c => c.Category.Name.ToLower()).ToListAsync();
            return Ok(data);
        }



        [HttpPost("BindBusinessWithCategory")]
        public async Task<IActionResult> BindBusinessWithCategory(
            [FromBody] BindBusinessWithCategoryModel model)
        {
            var business = await db.Businesses.FindAsync(model.businessId);

            if (business == null)
                return NotFound(model.businessId);

            if (model.categoryIds != null && model.categoryIds.Count > 0)
            {
                // Get existing categories for this business
                var existingCategoryIds = await db.BusinessCategories
                    .Where(x => x.BusinessId == model.businessId)
                    .Where(x => x.CategoryId.HasValue)
                    .Select(x => x.CategoryId.Value)
                    .ToListAsync();

                var newCategoryIds = model.categoryIds
                    .Distinct()
                    .Except(existingCategoryIds)
                    .ToList();

                // Add new categories only
                foreach (var categoryId in newCategoryIds)
                {
                    db.BusinessCategories.Add(new BusinessCategory
                    {
                        CategoryId = categoryId,
                        BusinessId = model.businessId
                    });
                }

                await db.SaveChangesAsync();
            }

            return Ok(business);
        }


        [HttpDelete("UnBindCategoryWithBusiness/{businessCategory}")]
        public async Task<IActionResult> UnBindCategoryWithBusiness(int businessCategory)
        {
            var checkBind = await db.BusinessCategories.FindAsync(businessCategory);
            if (checkBind == null) return NotFound(businessCategory);

            db.BusinessCategories.Remove(checkBind);
            await db.SaveChangesAsync();

            return Ok(checkBind);
        }


        [HttpPost]
        public async Task<IActionResult> AddCategory([FromBody] CategoryDto model)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            var category = await db.Categories.Where(c => c.Name.Trim() == model.Name.Trim()).FirstOrDefaultAsync();
            if (category != null) return Ok(category);

            var newCategory = new Category
            {
                Name = model.Name,
                Business_id = model.Business_id,
                EbayCategoryId = model.EbayCategoryId,
                LinkedCategoryId = model.LinkedCategoryId,
                ParentId = model.ParentId
            };

            await db.Categories.AddAsync(newCategory);
            await db.SaveChangesAsync();

            db.BusinessCategories.Add(new BusinessCategory
            {
                CategoryId = newCategory.Category_id,
                BusinessId = model.Business_id
            });

            await db.SaveChangesAsync();
                
            return Ok(newCategory);
        }


        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateCategory(int id, [FromBody] CategoryDto model)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            var category = await db.Categories.FindAsync(id);
            if (category == null) return BadRequest("Category not found");

            category.Name = model.Name;
            category.Business_id = model.Business_id;
            category.EbayCategoryId = model.EbayCategoryId;
            category.ParentId = model.ParentId;
            category.LinkedCategoryId = model.LinkedCategoryId;

            await db.SaveChangesAsync();
            return Ok(category);
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteCategory(int id)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            var category = await db.Categories.FindAsync(id);
            if (category == null) return BadRequest("Category not found");

            db.Categories.Remove(category);
            await db.SaveChangesAsync();
            return Ok(category);
        }
    }
}

public class CategoryDto
{

    public string Name { get; set; }
    public string? EbayCategoryId { get; set; }
    public int? Business_id { get; set; }
    public int? LinkedCategoryId { get; set; }
    public int? ParentId { get; set; }
}

public class BindBusinessWithCategoryModel
{
    public int businessId { get; set; }
    public List<int> categoryIds { get; set; }
}
