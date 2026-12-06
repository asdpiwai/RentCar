using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Rentcar.Data;
using Rentcar.DTOs;
using Rentcar.Models.Enums;
using System.Security.Claims;

namespace Rentcar.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class ManagersController : ControllerBase
    {
        private readonly RentcarDbContext _dbContext;
        public ManagersController(RentcarDbContext rentcarDbContext)
        {
            _dbContext = rentcarDbContext;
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
                default:
                    return (default, Forbid());
            }
            return (role, null);
        }

        [HttpGet("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<ResponseManagerDetailsDto>> GetManager(int id)
        {
            var validateResult = await ValidateUserAccount();
            if (validateResult.Error != null) return validateResult.Error;
            var responseManagerDetailsDto = await _dbContext.Managers.Where(m => m.Id == id)
                .Select(m => new ResponseManagerDetailsDto
                {
                    Id = m.Id,
                    Name = m.UserAccount.Person.Name,
                    Surname = m.UserAccount.Person.Surname,
                    Patronymic = m.UserAccount.Person.Patronymic,
                    DateOfBirth = m.UserAccount.Person.DateOfBirth,
                    PhoneNumber = m.UserAccount.Person.PhoneNumber,
                    Email = m.UserAccount.Email,
                    IsBlocked = m.UserAccount.IsBlocked,
                    BlockReason = m.UserAccount.BlockReason,
                    CreatedAt = m.UserAccount.CreatedAt,
                    BranchName = m.Branch.Name
                })
                .FirstOrDefaultAsync();
            if (responseManagerDetailsDto == null) return NotFound();
            return Ok(responseManagerDetailsDto);
        }
    }
}
