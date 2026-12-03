using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Rentcar.Data;
using Rentcar.DTOs;
using Rentcar.Models.Entities;
using Rentcar.Models.Enums;
using System.Security.Claims;

namespace Rentcar.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class CategoriesController : ControllerBase
    {
        private readonly RentcarDbContext _dbContext;
        public CategoriesController(RentcarDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        private async Task<(TypeRole Role, ActionResult? Error)> ValidateUserAccount()
        {
            var claim = User.FindFirst(ClaimTypes.NameIdentifier);
            if (claim == null) return (default, Unauthorized());
            var isIdParsed = int.TryParse(claim.Value, out int userAccountId);
            if (!isIdParsed) return (default, Unauthorized());
            var userAccount = await _dbContext.UserAccounts.FirstOrDefaultAsync(ua => ua.Id == userAccountId);
            if (userAccount == null) return (default, Forbid());
            if (userAccount.IsBlocked) return (default, Forbid());
            var claimRole = User.FindFirst(ClaimTypes.Role);
            if (claimRole == null) return (default, Unauthorized());
            var isRoleParsed = Enum.TryParse<TypeRole>(claimRole.Value, out TypeRole role);
            if (!isRoleParsed) return (default, Forbid());
            if (!Enum.IsDefined(role)) return (default, Forbid());
            if (userAccount.Role != role) return (default, Forbid());
            switch (role)
            {
                case TypeRole.Admin:
                    var adminExists = await _dbContext.Admins.AnyAsync(a => a.UserAccountId == userAccountId);
                    if (!adminExists) return (default, Forbid());
                    break;
                case TypeRole.Manager:
                    var managerExists = await _dbContext.Managers.AnyAsync(m => m.UserAccountId == userAccountId);
                    if (!managerExists) return (default, Forbid());
                    break;
                case TypeRole.Customer:
                    var customerExists = await _dbContext.Customers.AnyAsync(c => c.UserAccountId == userAccountId);
                    if (!customerExists) return (default, Forbid());
                    break;  
                default:
                    return (default, Forbid());
            }
            return (role, null);
        }

        [HttpGet]
        public async Task<ActionResult<List<ResponseCategoryDto>>> GetCategories(bool includeInactive = false)
        {
            var isAuthenticated = User.Identity?.IsAuthenticated ?? false;
            if (!isAuthenticated) includeInactive = false;
            if (isAuthenticated)
            {
                var validateResult = await ValidateUserAccount();
                if (validateResult.Error != null) return validateResult.Error;
                if (validateResult.Role == TypeRole.Customer) includeInactive = false;
            } 
            IQueryable<Category> categoryQuery = _dbContext.Categories;
            if (includeInactive == false)
            {
                categoryQuery = categoryQuery.Where(c => c.IsActive);
            }
            var categoriesDto = await categoryQuery.Select(category => new ResponseCategoryDto
            {
                Id = category.Id,
                Name = category.Name,
                BasePricePerDay = category.BasePricePerDay,
                Description = category.Description,
            }).ToListAsync();
            return Ok(categoriesDto);
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<ResponseCategoryDto>> GetCategory(int id)
        {
            var isAuthenticated = User.Identity?.IsAuthenticated ?? false;
            TypeRole? role = null;
            if (isAuthenticated)
            {
                var validateResult = await ValidateUserAccount();
                if (validateResult.Error != null) return validateResult.Error;
                role = validateResult.Role;
            }
            IQueryable<Category> categories = _dbContext.Categories;
            if (!isAuthenticated || role == TypeRole.Customer) categories = categories.Where(c => c.IsActive);
            var category = await categories.FirstOrDefaultAsync(c => c.Id == id);
            if (category == null) return NotFound();
            ResponseCategoryDto categoryDto = new ResponseCategoryDto()
            {
                Id = category.Id,
                Name = category.Name,
                BasePricePerDay = category.BasePricePerDay,
                Description = category.Description,
            };
            return Ok(categoryDto);
        }

        [HttpPost]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<ResponseCategoryDto>> AddCategory (CreateCategoryDto categoryDto)
        {
            var validateResult = await ValidateUserAccount();
            if (validateResult.Error != null) return validateResult.Error;
            var category = new Category()
            {
                Name = categoryDto.Name,
                BasePricePerDay = categoryDto.BasePricePerDay,
                Description = categoryDto.Description,
                CreatedAt = DateTime.UtcNow,
            };
            _dbContext.Categories.Add(category);
            await _dbContext.SaveChangesAsync();
            ResponseCategoryDto responseCategoryDto = new ResponseCategoryDto()
            {
                Id = category.Id,
                Name = category.Name,
                BasePricePerDay = category.BasePricePerDay,
                Description = category.Description,
            };
            return CreatedAtAction(nameof(GetCategory), new { id = responseCategoryDto.Id }, responseCategoryDto);
        }

        [HttpPut("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<ResponseCategoryDto>> UpdateCategory ( int id,CreateCategoryDto categoryDto)
        {
            var validateResult = await ValidateUserAccount();
            if (validateResult.Error != null) return validateResult.Error;
            var category = await _dbContext.Categories.FirstOrDefaultAsync(c => c.Id == id);
            if (category == null) return NotFound();
            category.Name = categoryDto.Name;
            category.BasePricePerDay = categoryDto.BasePricePerDay;
            category.Description = categoryDto.Description;
            await _dbContext.SaveChangesAsync();
            ResponseCategoryDto responseCategoryDto = new ResponseCategoryDto()
            {
                Id = category.Id,
                Name = category.Name,
                BasePricePerDay = category.BasePricePerDay,
                Description = category.Description,
            };
            return Ok(responseCategoryDto);
        }

        [HttpDelete("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteCategory (int id)
        {
            var validateResult = await ValidateUserAccount();
            if (validateResult.Error != null) return validateResult.Error;
            var category = await _dbContext.Categories.FirstOrDefaultAsync(c => c.Id == id);
            if (category == null) return NotFound();
            category.IsActive = false;
            await _dbContext.SaveChangesAsync();
            return NoContent();
        }
    }
}
