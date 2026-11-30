using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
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
    public class BookingsController : ControllerBase
    {
        private readonly RentcarDbContext _dbContext;
        public BookingsController (RentcarDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        private async Task<(TypeRole Role, int? CustomerId, ActionResult? Error)> ValidateUserAccount()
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
            if (!(Enum.IsDefined(role))) return (default, null, Forbid());
            if (userAccount.Role != role) return (default, null, Forbid());
            int? customerId = null;
            switch(role)
            {
                case TypeRole.Admin:
                    var adminExists = await _dbContext.Admins.AnyAsync(a => a.UserAccountId == userAccountId);
                    if (!adminExists) return (default, null, Forbid());
                    break;
                case TypeRole.Manager:
                    var managerExists = await _dbContext.Managers.AnyAsync(m => m.UserAccountId == userAccountId);
                    if (!managerExists) return (default, null, Forbid());
                    break;
                case TypeRole.Customer:
                    var customer = await _dbContext.Customers.FirstOrDefaultAsync(c => c.UserAccountId == userAccountId);
                    if (customer == null) return (default, null, Forbid());
                    customerId = customer.Id;
                    break;
                default:
                    return (default, null, Forbid());
            }
            return (role, customerId, null);
        }
        
        [HttpGet("{id}")]
        public async Task<ActionResult<ResponseBookingDto>> GetBooking (int id)
        {
            var validationResult = await ValidateUserAccount();
            if (validationResult.Error != null) return validationResult.Error;  
            var booking = await _dbContext.Bookings.FirstOrDefaultAsync(b => b.Id == id);
            if (booking == null) return NotFound();
            if (validationResult.Role == TypeRole.Customer)
            {
                if (validationResult.CustomerId != booking.CustomerId) return Forbid();
            }
            ResponseBookingDto responseBookingDtos = new ResponseBookingDto()
            {
                Id = booking.Id,
                CarId = booking.CarId,
                ReceivingBranchId = booking.ReceivingBranchId,
                ReturnBranchId = booking.ReturnBranchId,
                RentalStart = booking.RentalStart,
                RentalEnd = booking.RentalEnd,
                TotalPrice = booking.TotalPrice,
                Status = booking.Status,
                CreatedAt = booking.CreatedAt,
            };
            return Ok(responseBookingDtos);
        }

        [HttpGet]
        public async Task<ActionResult<List<ResponseBookingDto>>> GetBookings()
        {
            var validationResult = await ValidateUserAccount();
            if (validationResult.Error != null) return validationResult.Error;
            IQueryable<Booking> bookingsQuery = _dbContext.Bookings;
            if (validationResult.Role == TypeRole.Customer) bookingsQuery = bookingsQuery.Where(b => b.CustomerId == validationResult.CustomerId);
            var responseBookingDto = await bookingsQuery.Select(b => new ResponseBookingDto
            { 
                Id = b.Id,
                CarId = b.CarId,
                ReceivingBranchId= b.ReceivingBranchId,
                ReturnBranchId = b.ReturnBranchId,
                RentalEnd= b.RentalEnd,
                RentalStart= b.RentalStart,
                TotalPrice= b.TotalPrice,
                Status = b.Status,
                CreatedAt = b.CreatedAt,
            }).ToListAsync();
                return Ok(responseBookingDto); 
        }
        

        [HttpPost]
        public async Task<ActionResult<ResponseBookingDto>> AddBooking (CreateBookingDto createBookingDto)
        {
            var validationResult = await ValidateUserAccount();
            if (validationResult.Error != null) return validationResult.Error;
            if (validationResult.Role != TypeRole.Customer) return Forbid();
            if (validationResult.CustomerId == null) return Forbid();
            var car = await _dbContext.Cars.FirstOrDefaultAsync(c => c.Id == createBookingDto.CarId);
            if (car == null || !car.IsActive) return NotFound();
            if (car.Status != CarStatus.Available) return Conflict("Эта машина недоступна");
            var receivingBranch = await _dbContext.Branches.FirstOrDefaultAsync(b => b.Id == createBookingDto.ReceivingBranchId);
            if (receivingBranch == null || !receivingBranch.IsActive) return NotFound();
            var returnBranch = await _dbContext.Branches.FirstOrDefaultAsync(b => b.Id == createBookingDto.ReturnBranchId);
            if (returnBranch == null || !returnBranch.IsActive) return NotFound();
            var hasDateConflict = await _dbContext.Bookings
                    .Where(b => b.CarId == createBookingDto.CarId)
                    .Where(b => b.Status == BookingStatus.Active || b.Status == BookingStatus.Pending || b.Status == BookingStatus.Confirmed)
                    .AnyAsync(b => !(createBookingDto.RentalStart >= b.RentalEnd.AddHours(1)) || !(createBookingDto.RentalEnd.AddHours(1) <= b.RentalStart));
            if (hasDateConflict) return Conflict("Выбранное время пересекается с уже существующим бронированием");
            int rentalDays = (int)(Math.Ceiling(
                (createBookingDto.RentalEnd - createBookingDto.RentalStart).TotalHours / 24));
            var category = await _dbContext.Categories.FirstOrDefaultAsync(c => c.Id == car.CategoryId);
            if (category == null || !category.IsActive) return NotFound();
            decimal bookingPricePerDay = category.BasePricePerDay;
            var booking = new Booking()
            {
                CarId = createBookingDto.CarId,
                ReceivingBranchId = createBookingDto.ReceivingBranchId,
                ReturnBranchId = createBookingDto.ReturnBranchId,
                RentalStart = createBookingDto.RentalStart.UtcDateTime,
                RentalEnd = createBookingDto.RentalEnd.UtcDateTime,
                BookingPricePerDay = bookingPricePerDay,
                TotalPrice = bookingPricePerDay * rentalDays,
                CreatedAt = DateTime.UtcNow,
                CustomerId = validationResult.CustomerId.Value
            };
            _dbContext.Bookings.Add(booking);
            await _dbContext.SaveChangesAsync();
            ResponseBookingDto responseBookingDto = new ResponseBookingDto()
            {
                Id = booking.Id,
                CarId = booking.CarId,
                ReceivingBranchId = booking.ReceivingBranchId,
                ReturnBranchId = booking.ReturnBranchId,
                RentalEnd = booking.RentalEnd,
                RentalStart = booking.RentalStart,
                TotalPrice = booking.TotalPrice,
                Status = booking.Status,
                CreatedAt = booking.CreatedAt,
            };
            return CreatedAtAction(nameof(GetBooking), new {id = booking.Id}, responseBookingDto);
        }

        [HttpPut("{id}")]
        public async Task<ActionResult<ResponseBookingDto>> UpdateBooking (int id, CreateBookingDto createBookingDto)
        {
            var validationResult = await ValidateUserAccount();
            if (validationResult.Error != null) return validationResult.Error;
            IQueryable<Booking> bookings = _dbContext.Bookings;
            if (validationResult.Role == TypeRole.Customer) bookings = bookings.Where(b => b.CustomerId == validationResult.CustomerId);
            var booking = await bookings.FirstOrDefaultAsync(b => b.Id == id);
            if (booking == null) return NotFound();
            if (booking.Status != BookingStatus.Pending && booking.Status != BookingStatus.Confirmed) return Conflict("Этот заказ уже изменить нельзя");
            var timeNow = DateTime.UtcNow;
            if (timeNow >= booking.RentalStart) return Conflict("Нельзя изменить бронирование после наступления времени начала аренды");
            var receivingBranch = await _dbContext.Branches.FirstOrDefaultAsync(b => b.Id == createBookingDto.ReceivingBranchId);
            if (receivingBranch == null || !receivingBranch.IsActive) return NotFound();
            var returnBranch = await _dbContext.Branches.FirstOrDefaultAsync(b => b.Id == createBookingDto.ReturnBranchId);
            if (returnBranch == null || !returnBranch.IsActive) return NotFound();
            var car = await _dbContext.Cars.FirstOrDefaultAsync(c => c.Id == createBookingDto.CarId);
            if (car == null || !car.IsActive) return NotFound();
            if (car.Status != CarStatus.Available) return Conflict("Эта машина недоступна");
            var hasDateConflict = await bookings.Where(b => b.Id != id)
                    .Where(b => b.CarId == createBookingDto.CarId)
                    .Where(b => b.Status == BookingStatus.Active || b.Status == BookingStatus.Pending || b.Status == BookingStatus.Confirmed)
                    .AnyAsync(b => !(createBookingDto.RentalStart >= b.RentalEnd.AddHours(1)) && !(createBookingDto.RentalEnd.AddHours(1) <= b.RentalStart));
            if (hasDateConflict) return Conflict("Выбранное время пересекается с уже существующим бронированием");
            var category = await _dbContext.Categories.FirstOrDefaultAsync(c => c.Id == car.CategoryId);
            if (category == null || !category.IsActive) return NotFound();
            int rentalDays = (int)(Math.Ceiling(
                (createBookingDto.RentalEnd - createBookingDto.RentalStart).TotalHours / 24));
            if (booking.CarId != car.Id)
            {
                booking.BookingPricePerDay = category.BasePricePerDay;
            }
            booking.TotalPrice = booking.BookingPricePerDay * rentalDays;
            booking.CarId = createBookingDto.CarId;
            booking.ReceivingBranchId = createBookingDto.ReceivingBranchId;
            booking.ReturnBranchId = createBookingDto.ReturnBranchId;
            booking.RentalStart = createBookingDto.RentalStart.UtcDateTime;
            booking.RentalEnd = createBookingDto.RentalEnd.UtcDateTime;
            await _dbContext.SaveChangesAsync();
            ResponseBookingDto responseBookingDto = new ResponseBookingDto()
            {
                Id = booking.Id,
                CarId = booking.CarId,
                ReceivingBranchId = booking.ReceivingBranchId,
                ReturnBranchId = booking.ReturnBranchId,
                RentalStart = booking.RentalStart,
                RentalEnd = booking.RentalEnd,
                TotalPrice = booking.TotalPrice,
                Status = booking.Status,
                CreatedAt = booking.CreatedAt,
            };
            return Ok(responseBookingDto);
        }

        [HttpPatch("{id}/cancel")]
        public async Task<IActionResult> CancelBooking(int id)
        {
            var validationResult = await ValidateUserAccount();
            if (validationResult.Error != null) return validationResult.Error;
            IQueryable<Booking> bookings = _dbContext.Bookings;
            if (validationResult.Role == TypeRole.Customer) bookings = bookings.Where(b => b.CustomerId == validationResult.CustomerId);
            var booking = await bookings.FirstOrDefaultAsync(b => b.Id == id);
            if (booking == null) return NotFound();
            if (booking.Status != BookingStatus.Pending && booking.Status != BookingStatus.Confirmed) return Conflict("Это бронирование нельзя отменить");
            var timeNow = DateTime.UtcNow;
            if (timeNow >= booking.RentalStart) return Conflict("Нельзя отменить уже начавшееся бронирование");
            booking.Status = BookingStatus.Cancelled;
            await _dbContext.SaveChangesAsync();
            return NoContent();
        }
    }
}
