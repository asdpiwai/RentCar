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
    public class DriverLicensesController : ControllerBase
    {
        private readonly RentcarDbContext _dbContext;
        public DriverLicensesController(RentcarDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        [HttpGet("me")]
        [Authorize(Roles = "Customer")]
        public async Task<ActionResult<ResponseDriverLicenseDto>> GetDriverLicense()
        {
            var claim = User.FindFirst(ClaimTypes.NameIdentifier);
            if (claim == null) return Unauthorized();
            bool isIdParsed = int.TryParse(claim.Value, out var id);
            if (!isIdParsed) return Unauthorized();
            var customerInfo = await _dbContext.Customers
                .Where(c => c.UserAccountId == id)
                .Select(c => new
                {
                    DriverLicense = c.UserAccount.Person.DriverLicenses.FirstOrDefault(dl => dl.IsActive),
                    IsBlockedAccount = c.UserAccount.IsBlocked,
                })
                .FirstOrDefaultAsync();
            if (customerInfo == null) return NotFound();
            if (customerInfo.IsBlockedAccount) return Forbid();
            if (customerInfo.DriverLicense == null) return NotFound();
            ResponseDriverLicenseDto responseDriverLicenseDto = new ResponseDriverLicenseDto() 
            {
                DriverLicenseNumber = customerInfo.DriverLicense.DriverLicenseNumber,
                IssueDate = customerInfo.DriverLicense.IssueDate,
                ExpirationDate = customerInfo.DriverLicense.ExpirationDate,
                Status = customerInfo.DriverLicense.Status,
                VerificationDate = customerInfo.DriverLicense.VerificationDate,
                RejectionReason = customerInfo.DriverLicense.RejectionReason
            };
            return Ok(responseDriverLicenseDto);
        }

        [HttpPost]
        [Authorize(Roles = "Customer")]
        public async Task<ActionResult<ResponseDriverLicenseDto>> AddDriverLicense(CreateDriverLicenseDto createDriverLicenseDto)
        {
            var claim = User.FindFirst(ClaimTypes.NameIdentifier);
            if (claim == null) return Unauthorized();
            bool isIdParsed = int.TryParse(claim.Value, out int id);
            if (!isIdParsed ) return Unauthorized();
            var customerInfo = await _dbContext.Customers
                .Where(c => c.UserAccountId == id)
                .Select(c => new
                {
                    PersonId = c.UserAccount.PersonId,
                    IsBlockedAccount = c.UserAccount.IsBlocked,
                    HasActiveLicense = c.UserAccount.Person.DriverLicenses.Any(dl => dl.IsActive)
                })
                .FirstOrDefaultAsync();
            if (customerInfo == null) return NotFound();
            if (customerInfo.IsBlockedAccount) return Forbid();
            if (customerInfo.HasActiveLicense) return Conflict();
            var driverLicense = new DriverLicense()
            {
                DriverLicenseNumber = createDriverLicenseDto.DriverLicenseNumber,
                IssueDate = createDriverLicenseDto.IssueDate,
                ExpirationDate = createDriverLicenseDto.ExpirationDate,
                PersonId = customerInfo.PersonId,
                CreatedAt = DateTime.UtcNow,
            };
            _dbContext.DriverLicenses.Add(driverLicense);
            await _dbContext.SaveChangesAsync();
            ResponseDriverLicenseDto responseDriverLicenseDto = new ResponseDriverLicenseDto()
            {
                DriverLicenseNumber = driverLicense.DriverLicenseNumber,
                IssueDate = driverLicense.IssueDate,
                ExpirationDate = driverLicense.ExpirationDate,
                Status = driverLicense.Status,
            };
            return StatusCode(201, responseDriverLicenseDto);
        }

        [HttpGet("pending")]
        [Authorize(Roles = "Manager")]
        public async Task<ActionResult<List<ResponsePendingDriverLicenseDto>>> GetPendingDriverLicenses()
        {
            var claim = User.FindFirst(ClaimTypes.NameIdentifier);
            if (claim == null) return Unauthorized();
            var isIdParsed = int.TryParse(claim.Value, out int userAccountId);
            if (!isIdParsed) return Unauthorized();
            var managerInfo = await _dbContext.Managers.Where(m => m.UserAccountId == userAccountId)
                .Select(m => new
            {
                IsBlockedAccount = m.UserAccount.IsBlocked
            })
                .FirstOrDefaultAsync();
            if (managerInfo == null) return Forbid();
            if (managerInfo.IsBlockedAccount) return Forbid();
            var responsePendingDriverLicenseDto = await _dbContext.DriverLicenses
                .Where(dl => dl.Person.UserAccount != null && !dl.Person.UserAccount.IsBlocked)
                .Where(dl => dl.Status == VerificationStatus.WaitingForVerification)
                .Select(dl => new ResponsePendingDriverLicenseDto()
                {
                    Id = dl.Id,
                    DriverLicenseNumber = dl.DriverLicenseNumber,
                    IssueDate = dl.IssueDate,
                    ExpirationDate = dl.ExpirationDate,
                    PersonId = dl.PersonId,
                    CreatedAt = dl.CreatedAt,
                    Name = dl.Person.Name,
                    Surname = dl.Person.Surname,
                    Patronymic = dl.Person.Patronymic
                })
                .ToListAsync();
            return Ok(responsePendingDriverLicenseDto);
        }

        [HttpPut("{id}/verification")]
        [Authorize(Roles = "Manager")]
        public async Task<IActionResult> VerifyDriverLicense(int id, VerificationDriverLicenseDto verificationDriverLicenseDto)
        {
            var claim = User.FindFirst(ClaimTypes.NameIdentifier);
            if (claim == null) return Unauthorized();
            var isManagerIdParsed = int.TryParse(claim.Value, out int userAccountId);
            if (!isManagerIdParsed) return Unauthorized();
            var managerInfo = await _dbContext.Managers
                .Where(m => m.UserAccountId == userAccountId)
                .Select(m => new
                {
                    Id = m.Id,
                    IsBlockedAccount = m.UserAccount.IsBlocked
                })
                .FirstOrDefaultAsync();
            var driverLicenseInfo = await _dbContext.DriverLicenses
                .Where(dl => dl.Id == id)
                .Select(dl => new
                {
                    DriverLicense = dl,
                    IsOwnerAccountBlockedOrMissing = dl.Person.UserAccount == null || dl.Person.UserAccount.IsBlocked
                }).FirstOrDefaultAsync();
            if (managerInfo == null) return Forbid();
            if (managerInfo.IsBlockedAccount) return Forbid();
            if (driverLicenseInfo == null) return NotFound();
            if (driverLicenseInfo.DriverLicense.Status != VerificationStatus.WaitingForVerification) return Conflict();
            var dateNow = DateOnly.FromDateTime(DateTime.UtcNow);
            if (verificationDriverLicenseDto.Status == VerificationStatus.Approved)
            {
                if (driverLicenseInfo.DriverLicense.IssueDate > dateNow || driverLicenseInfo.DriverLicense.ExpirationDate < dateNow) return Conflict();
                if (driverLicenseInfo.IsOwnerAccountBlockedOrMissing) return Forbid();
            }
            driverLicenseInfo.DriverLicense.Status = verificationDriverLicenseDto.Status;
            driverLicenseInfo.DriverLicense.VerificationDate = DateTime.UtcNow;
            driverLicenseInfo.DriverLicense.ManagerId = managerInfo.Id;
            driverLicenseInfo.DriverLicense.RejectionReason = verificationDriverLicenseDto.RejectionReason;
            await _dbContext.SaveChangesAsync();
            return NoContent();
        }

    }
}
