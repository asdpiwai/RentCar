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
    [Authorize]
    public class BranchesController : ControllerBase
    {
        private readonly RentcarDbContext _dbContext;
        public BranchesController(RentcarDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        private async Task<(TypeRole Role, int? ManagerBranchId, ActionResult? Error)> ValidateUserAccount()
        {
            var claim = User.FindFirst(ClaimTypes.NameIdentifier);
            if (claim == null) return (default, null, Unauthorized());
            var isIdParsed = int.TryParse(claim.Value, out int userAccountId);
            if (!isIdParsed) return (default, null, Unauthorized());
            var userAccount = await _dbContext.UserAccounts.FirstOrDefaultAsync(ua => ua.Id == userAccountId);
            if (userAccount == null) return (default, null, Forbid());
            if (userAccount.IsBlocked) return (default, null, Forbid());
            var claimRole = User.FindFirst(ClaimTypes.Role);
            if (claimRole == null) return (default, null, Unauthorized());
            var isRoleParsed = Enum.TryParse<TypeRole>(claimRole.Value, out TypeRole role);
            if (!isRoleParsed) return (default, null, Forbid());
            if (!Enum.IsDefined(role)) return (default, null, Forbid());
            if (userAccount.Role != role) return (default, null, Forbid());
            int? managerBranchId = null;
            switch (role)
            {
                case TypeRole.Admin:
                    var adminExists = await _dbContext.Admins.AnyAsync(a => a.UserAccountId == userAccountId);
                    if (!adminExists) return (default, null, Forbid());
                    break;
                case TypeRole.Manager:
                    var manager = await _dbContext.Managers.FirstOrDefaultAsync(m => m.UserAccountId == userAccountId);
                    if (manager == null) return (default, null, Forbid());
                    managerBranchId = manager.BranchId;
                    break;
                case TypeRole.Customer:
                    var customerExists = await _dbContext.Customers.AnyAsync(c => c.UserAccountId == userAccountId);
                    if (!customerExists) return (default, null, Forbid());

                    break;
                default:
                    return (default, null, Forbid());
            }
            return (role, managerBranchId, null);
        }

        [HttpGet]
        public async Task<ActionResult<List<ResponseBranchDto>>> GetBranches (bool includeInactive = false)
        {
            var validateResult = await ValidateUserAccount();
            if (validateResult.Error != null) return validateResult.Error;
            if (validateResult.Role == TypeRole.Customer) includeInactive = false;
            IQueryable<Branch> branchQuery = _dbContext.Branches;
            if (!includeInactive ) branchQuery = branchQuery.Where(b => b.IsActive);
            var branchDto = await branchQuery.Select(branch => new ResponseBranchDto
            {
                Id = branch.Id,
                Name = branch.Name,
                Address = branch.Address,
                Capacity = branch.Capacity,
            }).ToListAsync();
            return Ok(branchDto);
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<ResponseBranchDto>> GetBranch(int id)
        {
            var validateResult = await ValidateUserAccount();
            if (validateResult.Error != null) return validateResult.Error;
            IQueryable<Branch> branchesQuery = _dbContext.Branches;
            if (validateResult.Role == TypeRole.Customer) branchesQuery = branchesQuery.Where(b => b.IsActive);
            var branch = await branchesQuery.FirstOrDefaultAsync(b => b.Id == id);
            if (branch == null) return NotFound();
            ResponseBranchDto branchDto = new ResponseBranchDto()
            {
                Id = branch.Id,
                Name = branch.Name,
                Address = branch.Address,
                Capacity = branch.Capacity,
            };
            return Ok(branchDto);
        }

        [Authorize(Roles = "Admin")]
        [HttpPost]
        public async Task<ActionResult<ResponseBranchDto>> AddBranch (CreateBranchDto createBranchDto)
        {
            var validateResult = await ValidateUserAccount();
            if (validateResult.Error != null) return validateResult.Error;
            var branch = new Branch()
            {
                Capacity = createBranchDto.Capacity,
                Name = createBranchDto.Name,
                Address = createBranchDto.Address,
                CreatedAt = DateTime.UtcNow,
            };
            _dbContext.Branches.Add(branch);
            await _dbContext.SaveChangesAsync();
            ResponseBranchDto responseBranchDto = new ResponseBranchDto()
            {
                Id = branch.Id,
                Name = branch.Name,
                Address = branch.Address,
                Capacity= branch.Capacity,
            };
            return CreatedAtAction(nameof(GetBranch), new { id = responseBranchDto.Id }, responseBranchDto);
        }

        [Authorize(Roles = "Admin, Manager")]
        [HttpPut("{id}")]
        public async Task<ActionResult<ResponseBranchDto>> UpdateBranch (int id, CreateBranchDto createBranchDto)
        {
            var validateResult = await ValidateUserAccount();
            if (validateResult.Error != null) return validateResult.Error;
            if (validateResult.Role == TypeRole.Manager && validateResult.ManagerBranchId != id) return Forbid();
            var branch = await _dbContext.Branches.FirstOrDefaultAsync(b => b.Id == id);
            if (branch == null) return NotFound();
            if (await _dbContext.Cars.CountAsync(c => c.BranchId == id) > createBranchDto.Capacity) return Conflict();
            branch.Name = createBranchDto.Name;
            branch.Address = createBranchDto.Address;
            branch.Capacity = createBranchDto.Capacity;
            await _dbContext.SaveChangesAsync();
            ResponseBranchDto responseBranchDto = new ResponseBranchDto()
            {
                Id = branch.Id,
                Name = branch.Name,
                Address = branch.Address,
                Capacity = branch.Capacity,
            };
            return Ok(responseBranchDto);
        }

        [Authorize(Roles = "Admin")]
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteBranch (int id)
        {
            var validateResult = await ValidateUserAccount();
            if (validateResult.Error != null) return validateResult.Error;
            var branch = await _dbContext.Branches.FirstOrDefaultAsync(b => b.Id == id);
            if (branch == null) return NotFound();
            if (await _dbContext.Cars.AnyAsync(c => c.BranchId == id)) return Conflict();
            branch.IsActive = false;
            await _dbContext.SaveChangesAsync();
            return NoContent();
        }
    }
}
