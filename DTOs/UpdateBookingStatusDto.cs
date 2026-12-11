using Rentcar.Models.Enums;
using System.ComponentModel.DataAnnotations;

namespace Rentcar.DTOs
{
    public class UpdateBookingStatusDto
    {
        [Required]
        public BookingStatus? Status { get; set; }
    }
}
