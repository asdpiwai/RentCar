using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Rentcar.Data;
using Rentcar.DTOs;
using Rentcar.Models.Entities;
using Rentcar.Models.Enums;
using System.Security.Claims;

namespace Rentcar.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(Roles = "Admin")]
    public class AdminController : ControllerBase
    {
        private readonly RentcarDbContext _dbContext;
        public AdminController(RentcarDbContext rentcarDbContext)
        {
            _dbContext = rentcarDbContext;
        }

        [HttpPost("managers")]
        public async Task<ActionResult<ResponseManagerDetailsDto>> AddManager(CreateManagerDto createManagerDto)
        {
            var claim = User.FindFirst(ClaimTypes.NameIdentifier);
            if (claim == null) return Unauthorized();
            var isIdParsed = int.TryParse(claim.Value, out int userAccountId);
            if (!isIdParsed) return Unauthorized();
            var adminInfo = await _dbContext.Admins.Where(a =>  a.UserAccountId == userAccountId)
                .Select(a => new
                {
                    IsBlockedAccount = a.UserAccount.IsBlocked
                })
                .FirstOrDefaultAsync();
            if (adminInfo == null) return Forbid();
            if (adminInfo.IsBlockedAccount) return Forbid();
            var email = createManagerDto.Email.Trim().ToLowerInvariant();
            var phone = createManagerDto.PhoneNumber.Trim();
            var emailUserAccount = await _dbContext.UserAccounts.FirstOrDefaultAsync(ua => ua.Email == email);
            if (emailUserAccount != null) return Conflict("Аккаунт с этой почтой уже существует");
            var person = await _dbContext.Persons.FirstOrDefaultAsync(p => p.PhoneNumber == phone);
            if (person != null) return Conflict("Человек с этим номером уже зарегистрирован");
            var branch = await _dbContext.Branches.FirstOrDefaultAsync(b => b.Id == createManagerDto.BranchId);
            if (branch == null) return NotFound();
            if (!branch.IsActive) return Conflict("Выбранный филиал неактивен");
            var timeNow = DateTime.UtcNow;
            var newPerson = new Person()
            {
                Name = createManagerDto.Name,
                Surname = createManagerDto.Surname,
                Patronymic = createManagerDto.Patronymic,
                DateOfBirth = createManagerDto.DateOfBirth,
                PhoneNumber = phone,
                CreatedAt = timeNow
            };
            var newUserAccount = new UserAccount()
            {
                Email = email,
                CreatedAt = timeNow,
                Role = TypeRole.Manager,
                Person = newPerson,
            };
            var passwordHasher = new PasswordHasher<UserAccount>();
            var passwordHash = passwordHasher.HashPassword(newUserAccount, createManagerDto.Password);
            newUserAccount.PasswordHash = passwordHash;
            var manager = new Manager();
            manager.Branch = branch;
            manager.UserAccount = newUserAccount;
            _dbContext.Add(manager);
            try
            {
                await _dbContext.SaveChangesAsync();
            }
            catch (DbUpdateException ex)
            {
                if (ex.GetBaseException() is PostgresException postgresException && postgresException.SqlState == PostgresErrorCodes.UniqueViolation) return Conflict();
                throw;
            }
            var responseManagerDetailsDto = new ResponseManagerDetailsDto()
            {
                Id = manager.Id,
                Name = newPerson.Name,
                Surname = newPerson.Surname,
                Patronymic = newPerson.Patronymic,
                DateOfBirth= newPerson.DateOfBirth,
                PhoneNumber = newPerson.PhoneNumber,
                Email = newUserAccount.Email,
                IsBlocked = newUserAccount.IsBlocked,
                BlockReason = newUserAccount.BlockReason,
                CreatedAt = newUserAccount.CreatedAt,
                BranchName = branch.Name
            };
            return CreatedAtAction(nameof(ManagersController.GetManager), "Managers", new { id = manager.Id }, responseManagerDetailsDto);
        }
    }
}
