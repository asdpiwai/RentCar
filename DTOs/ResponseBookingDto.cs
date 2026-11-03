using Rentcar.Models.Enums;

namespace Rentcar.DTOs
{
    public class ResponseBookingDto
    {
        public int Id { get; set; }
        public int CarId { get; set; }
        public int ReceivingBranchId { get; set; }
        public int ReturnBranchId { get; set; }
        public DateTime RentalStart { get; set; }
        public DateTime RentalEnd { get; set; }
        public decimal TotalPrice { get; set; }
        public BookingStatus Status { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
