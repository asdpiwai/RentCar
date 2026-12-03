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
    public class CarsController : ControllerBase
    {
        private readonly RentcarDbContext _dbContext;
        public CarsController(RentcarDbContext dbContext)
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
        public async Task<ActionResult<List<ResponseCarDto>>> GetCars(int? categoryId, int? branchId, bool includeInactive = false)
        {
            var isAuthenticated = User.Identity?.IsAuthenticated ?? false;
            if (!isAuthenticated) includeInactive = false;
            if (isAuthenticated)
            {
                var validateResult = await ValidateUserAccount();
                if (validateResult.Error != null) return validateResult.Error;
                if (validateResult.Role == TypeRole.Customer) includeInactive = false;
            }           
            IQueryable<Car> cars = _dbContext.Cars;
            if (!includeInactive) cars = cars.Where(c => c.IsActive);
            if (categoryId != null)
            {
                cars = cars.Where(c => c.CategoryId == categoryId.Value);
            }
            if (branchId != null)
            {
                cars = cars.Where(c => c.BranchId == branchId.Value);
            }
            var tmpCarDTO = cars.Select(car => new ResponseCarDto
            {
                Id = car.Id,
                Brand = car.Brand,
                Model = car.Model,
                Year = car.Year,
                Mileage = car.Mileage,
                Status = car.Status,
                CategoryId = car.CategoryId,
                BranchId = car.BranchId,
                CategoryName = car.Category.Name,
                BranchName = car.Branch != null ? car.Branch.Name : null,
            });
            var carDTO = await tmpCarDTO.ToListAsync();
            return Ok(carDTO);
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<ResponseCarDto>> GetCar(int id)
        {
            var isAuthenticated = User.Identity?.IsAuthenticated ?? false;
            TypeRole? role = null;
            if (isAuthenticated)
            {
                var validateResult = await ValidateUserAccount();
                if (validateResult.Error != null) return validateResult.Error;
                role = validateResult.Role;
            }
            IQueryable<Car> cars = _dbContext.Cars;
            if (!isAuthenticated || role == TypeRole.Customer) cars = cars.Where(c => c.IsActive);
            var car = await cars.Include(c => c.Category).Include(c => c.Branch).FirstOrDefaultAsync(c => c.Id == id);
            if (car == null) return NotFound();
            ResponseCarDto carDto = new ResponseCarDto()
            {
                Id = car.Id,
                Brand = car.Brand,
                Model = car.Model,
                Year = car.Year,
                Mileage = car.Mileage,
                Status = car.Status,
                CategoryId = car.CategoryId,
                BranchId = car.BranchId,
                CategoryName = car.Category.Name,
                BranchName = car.Branch?.Name,
            };
            return Ok(carDto);
        }

        [HttpPost]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<ResponseCarDto>> AddCar(CreateCarDto createCarDto)
        {
            var validateResult = await ValidateUserAccount();
            if (validateResult.Error != null) return validateResult.Error;
            var category = await _dbContext.Categories.FirstOrDefaultAsync(c => c.Id == createCarDto.CategoryId);
            if (category == null || !category.IsActive) return NotFound();
            Branch? branch = null;
            if (createCarDto.BranchId != null)
            {
                branch = await _dbContext.Branches.FirstOrDefaultAsync(b => b.Id == createCarDto.BranchId);
                if (branch == null || !branch.IsActive) return NotFound();

            }
            bool vinExists = await _dbContext.Cars.AnyAsync(c => c.VIN == createCarDto.VIN);
            if (vinExists) return Conflict("Автомобиль с таким VIN номером уже существует");
            bool licensePlateExists = await _dbContext.Cars.AnyAsync(c => c.LicensePlate == createCarDto.LicensePlate);
            if (licensePlateExists) return Conflict("Автомобиль с таким государственным номером уже существует");
            var car = new Car()
            {
                Brand = createCarDto.Brand,
                Model = createCarDto.Model,
                Year = createCarDto.Year,
                LicensePlate = createCarDto.LicensePlate,
                VIN = createCarDto.VIN,
                CategoryId = createCarDto.CategoryId,
                BranchId = createCarDto.BranchId,
                Mileage = createCarDto.Mileage,
                CreatedAt = DateTime.UtcNow,
            };
            _dbContext.Cars.Add(car);
            await _dbContext.SaveChangesAsync();
            ResponseCarDto responseCarDto = new ResponseCarDto()
            {
                Id = car.Id,
                Brand = car.Brand,
                Model = car.Model,
                Year = car.Year,
                Mileage = car.Mileage,
                Status = car.Status,
                CategoryId = car.CategoryId,
                BranchId = car.BranchId,
                CategoryName = category.Name,
                BranchName = branch != null ? branch.Name : null,
            };
            return CreatedAtAction(nameof(GetCar), new { id = car.Id }, responseCarDto);
        }

        [HttpPut("{id}")]
        [Authorize(Roles = "Admin, Manager")]
        public async Task<ActionResult<ResponseCarDto>> UpdateCar (int id, CreateCarDto createCarDto)
        {
            var validateResult = await ValidateUserAccount();
            if (validateResult.Error != null) return validateResult.Error;
            var car = await _dbContext.Cars.FirstOrDefaultAsync(c => c.Id == id);
            if (car == null) return NotFound();
            if (validateResult.Role == TypeRole.Manager)
            {
                if (car.BranchId != validateResult.ManagerBranchId) return Forbid();
            }
            var category = await _dbContext.Categories.FirstOrDefaultAsync(c => c.Id == createCarDto.CategoryId);
            if (category == null || !category.IsActive) return NotFound();
            Branch? branch = null;
            if (createCarDto.BranchId != null)
            {
                branch = await _dbContext.Branches.FirstOrDefaultAsync(b => b.Id == createCarDto.BranchId);
                if (branch == null || !branch.IsActive) return NotFound();

            }
            bool vinExists = await _dbContext.Cars.AnyAsync(c => c.VIN == createCarDto.VIN && c.Id != id);
            if (vinExists) return Conflict("Автомобиль с таким VIN номером уже существует");
            bool licensePlateExists = await _dbContext.Cars.AnyAsync(c => c.LicensePlate == createCarDto.LicensePlate && c.Id != id);
            if (licensePlateExists) return Conflict("Автомобиль с таким государственным номером уже существует");
            if (createCarDto.Mileage < car.Mileage) return Conflict("Пробег не может уменьшиться");
            car.Brand = createCarDto.Brand;
            car.Model = createCarDto.Model;
            car.Year = createCarDto.Year;
            car.LicensePlate = createCarDto.LicensePlate;
            car.VIN = createCarDto.VIN;
            car.CategoryId = createCarDto.CategoryId;
            car.BranchId = createCarDto.BranchId;
            car.Mileage = createCarDto.Mileage;
            await _dbContext.SaveChangesAsync();
            ResponseCarDto responseCarDto = new ResponseCarDto()
            {
                Id = car.Id,
                Brand = car.Brand,
                Model = car.Model,
                Year = car.Year,
                Mileage = car.Mileage,
                Status = car.Status,
                CategoryId = car.CategoryId,
                BranchId = car.BranchId,
                CategoryName = category.Name,
                BranchName = branch == null ? null : branch.Name,
            };
            return Ok(responseCarDto);
        }

        [HttpDelete("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteCar (int id)
        {
            var validateResult = await ValidateUserAccount();
            if (validateResult.Error != null) return validateResult.Error;
            var car = await _dbContext.Cars.FirstOrDefaultAsync(c => c.Id == id);
            if (car == null) return NotFound();
            car.IsActive = false;
            await _dbContext.SaveChangesAsync();
            return NoContent();
        }
    }
}
