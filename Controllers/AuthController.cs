using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Rentcar.Data;
using Rentcar.DTOs;
using Microsoft.AspNetCore.Identity;
using Rentcar.Models.Entities;
using Rentcar.Models.Enums;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;

namespace Rentcar.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AuthController : ControllerBase
    {
        private readonly RentcarDbContext _dbContext;
        private readonly IConfiguration _configuration;
        public AuthController (RentcarDbContext rentcarDbContext, IConfiguration configuration)
        {
            _dbContext = rentcarDbContext;
            _configuration = configuration;
        }

        [HttpPost("register")]
        public async Task<ActionResult<ResponseRegistrationDto>> Register (CreateCustomerRegistrationDto createCustomerRegistrationDto)
        {
            var email = createCustomerRegistrationDto.Email.Trim().ToLowerInvariant();
            var phone = createCustomerRegistrationDto.PhoneNumber.Trim();
            var userAccount = await _dbContext.UserAccounts.FirstOrDefaultAsync(u => u.Email == email);
            if (userAccount != null) return Conflict("Аккаунт с этой почтой уже существует");
            var person = await _dbContext.Persons.FirstOrDefaultAsync(p => p.PhoneNumber == phone);
            if (person != null) return Conflict("Человек с этим номером уже зарегистрирован");
            var timeNow = DateTime.UtcNow;
            var newUserAccount = new UserAccount()
            {
                Email = email,
                CreatedAt = timeNow,
                Role = TypeRole.Customer,
            };
            var passwordHasher = new PasswordHasher<UserAccount>();
            var passwordHash = passwordHasher.HashPassword(newUserAccount, createCustomerRegistrationDto.Password);
            newUserAccount.PasswordHash = passwordHash;
            var newPerson = new Person()
            {
                Name = createCustomerRegistrationDto.Name,
                Surname = createCustomerRegistrationDto.Surname,
                Patronymic = createCustomerRegistrationDto.Patronymic,
                DateOfBirth = createCustomerRegistrationDto.DateOfBirth,
                PhoneNumber = phone,
                CreatedAt = timeNow,
            };
            newUserAccount.Person = newPerson;
            var customer = new Customer();
            customer.UserAccount = newUserAccount;
            _dbContext.Add(customer);
            await _dbContext.SaveChangesAsync();
            var responseRegistrationDto = new ResponseRegistrationDto
            {
                Email = email,
                Message = "Профиль успешно создан"
            };
            return CreatedAtAction(nameof(CustomersController.GetCustomerProfile), "Customers", null, responseRegistrationDto);
        }

        [HttpPost("login")]
        public async Task<ActionResult<ResponseLoginDto>> Login(LoginDto loginDto)
        {
            var email = loginDto.Email.Trim().ToLowerInvariant();
            var account = await _dbContext.UserAccounts.FirstOrDefaultAsync(a => a.Email == email);
            if (account == null) return Unauthorized("Неверный Email или пароль");
            if (account.IsBlocked) return StatusCode(StatusCodes.Status403Forbidden, account.BlockReason != null ? account.BlockReason : "Аккаунт заблокирован по неизвестной причине");
            var passwordHasher = new PasswordHasher<UserAccount>();
            var passwordVerificationResult = passwordHasher.VerifyHashedPassword(account, account.PasswordHash, loginDto.Password);
            if(passwordVerificationResult == PasswordVerificationResult.Failed) return Unauthorized("Неверный Email или пароль");
            List<Claim> claims = new List<Claim>()
            {
                new Claim(ClaimTypes.Email, account.Email),
                new Claim(ClaimTypes.NameIdentifier, account.Id.ToString()),
                new Claim(ClaimTypes.Role, account.Role.ToString()),
            };
            var key = _configuration["Jwt:Key"];
            if (string.IsNullOrWhiteSpace(key)) throw new InvalidOperationException("Jwt:Key не задан");
            var symmetricSecurityKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key));
            var signingCredentials = new SigningCredentials(symmetricSecurityKey, SecurityAlgorithms.HmacSha256);
            var timeNow = DateTime.UtcNow;
            var expiresMinutes = int.Parse(_configuration["Jwt:ExpiresMinutes"]!);
            var jwtSecurityToken = new JwtSecurityToken(_configuration["Jwt:Issuer"], _configuration["Jwt:Audience"], claims, timeNow, timeNow.AddMinutes(expiresMinutes), signingCredentials);
            var jwtSecurityTokenHandler = new JwtSecurityTokenHandler();
            var jwt = jwtSecurityTokenHandler.WriteToken(jwtSecurityToken);
            var responseLoginDto = new ResponseLoginDto()
            {
                Email = account.Email,
                Message = "Авторизация прошла успешно",
                AccessToken = jwt
            };
            return Ok(responseLoginDto);
        }
    }
}
