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
    public class CustomersController : ControllerBase
    {
        private readonly RentcarDbContext _dbContext;
        public CustomersController(RentcarDbContext rentcarDbContext)
        {
            _dbContext = rentcarDbContext;
        }

        [HttpGet("me")]
        [Authorize(Roles = "Customer")]
        public async Task<ActionResult<ResponseCustomerDto>> GetCustomerProfile()
        {
            var claim = User.FindFirst(ClaimTypes.NameIdentifier);
            if (claim == null) return Unauthorized();
            bool isIdParsed = int.TryParse(claim.Value, out int id);
            if (!isIdParsed) return Unauthorized();
            var responseCustomerDto = await _dbContext.Customers
                .Where(c => c.UserAccountId == id)
                .Select(c => new ResponseCustomerDto
                {
                    Email = c.UserAccount.Email,
                    IsBlocked = c.UserAccount.IsBlocked,
                    BlockReason = c.UserAccount.BlockReason,
                    CreatedAt = c.UserAccount.CreatedAt,
                    Name = c.UserAccount.Person.Name,
                    Surname = c.UserAccount.Person.Surname,
                    Patronymic = c.UserAccount.Person.Patronymic,
                    DateOfBirth = c.UserAccount.Person.DateOfBirth,
                    PhoneNumber = c.UserAccount.Person.PhoneNumber,
                    StatusDriverLicense = c.UserAccount.Person.DriverLicenses.Where(dl => dl.IsActive).Select(dl => (VerificationStatus?)dl.Status).FirstOrDefault(),
                })
                .FirstOrDefaultAsync();
            if (responseCustomerDto == null) return NotFound();
            return Ok(responseCustomerDto);
        }
    }
}
