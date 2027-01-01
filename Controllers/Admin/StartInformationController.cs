using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Universal_server.Data;
using Universal_server.Models;
using static Microsoft.EntityFrameworkCore.DbLoggerCategory;

namespace Universal_server.Controllers.Admin
{
    [Route("api/[controller]")]
    [ApiController]
    public class StartInformationController : ControllerBase
    {
        UniversalDbContext dbContext;
        UserManager<IdentityUserData> _userManager;
        public StartInformationController(UniversalDbContext dbContext, UserManager<IdentityUserData> userManager)
        {
            this.dbContext = dbContext;
            _userManager = userManager;
        }

        [Authorize]
        [HttpGet("{businessId}")]
        public async Task<IActionResult> GetDutyInfo(int businessId)
        {
            var user = await _userManager.GetUserAsync(User);

            int CountUnProccessedImages = 0;
            int CountUnnScrapedItems = 0;
            int CountUnPublishedItems = 0;
            int CountUnPublishedOnMarket = 0;
            int CountOfNewTasks = 0;

            var unProccessedInventory = await dbContext.Inventories
                .Include(i => i.ItemCondition)
                .Include(i => i.platform)
                .Include(i => i.Size)
                .Include(i => i.Category)
                .Include(i => i.Item).ThenInclude(i => i.Images)
                .Include(i => i.Item).ThenInclude(i => i.CarBrand)
                .Where(i => i.Item.CategoryId == null || i.ItemCondition == null || i.SitePrice == null)
                .Where(i => i.Status == null)
                .Where(i => !i.IsSold)
                .Where(i => i.Business_id == businessId).ToListAsync();

            var unScrapedItems = await dbContext.Inventories.Where(i => !i.IsProccessedInInventory && i.Business_id == businessId).ToListAsync();

            var business = await dbContext.Businesses.FindAsync(businessId);
            if (!business.Role.IsNullOrEmpty() && business.Role.Contains("Manager"))
            {
                var allTasks = await dbContext.Features
                .Where(i => i.Status.Contains("New"))
                .Where(t => t.visible == true)
                .ToListAsync();

                CountOfNewTasks = allTasks.Count;
            }
            else
            {
                var Tasks = await dbContext.GlobalOrders.Include(o => o.OrderStatus).Where(i => i.Business_id == businessId)
               .Where(i => i.OrderStatus.StatusEn.Contains("In progress"))
               .ToListAsync();

                CountOfNewTasks = Tasks.Count;
            }

            var unPublishedItems = await dbContext.Inventories
                .Where(i => i.Business_id == businessId)
                .Where(i => !dbContext.Inventory_Published_Items.Any(p =>
                    p.Inventory_id == i.Inventory_id &&
                    p.Platform_id == 10 &&
                    p.PublishedOn != null))
                .ToListAsync();

            var unPublishedItemsOnMarket = await dbContext.Inventories
                .Where(i => i.Business_id == businessId)
                .Where(i => !dbContext.Inventory_Published_Items.Any(p =>
                    p.Inventory_id == i.Inventory_id &&
                    p.Platform_id == 11 &&
                    p.PublishedOn != null))
                .ToListAsync();


            CountUnPublishedOnMarket = unPublishedItemsOnMarket.Count;
            CountUnProccessedImages = unProccessedInventory.Count;
            CountUnnScrapedItems = unScrapedItems.Count;
            CountUnPublishedItems = unPublishedItems.Count;

            return Ok(new
            {
                CountUnProccessedImages = CountUnProccessedImages,
                CountUnnScrapedItems = 0,
                CountUnPublishedItems = CountUnPublishedItems,
                CountOfNewTasks = CountOfNewTasks,
                countUnPublishedOnMarket = CountUnPublishedOnMarket
            });


        }
    }
}
