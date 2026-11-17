using Rentcar.Models.Enums;

namespace Rentcar.DTOs
{
    public class ResponseCustomerDto
    {
        public string Email { get; set; } = string.Empty;
        public bool IsBlocked { get; set; }
        public string? BlockReason { get; set; }
        public DateTime CreatedAt { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Surname { get; set; } = string.Empty;
        public string? Patronymic { get; set; }
        public DateOnly DateOfBirth { get; set; }
        public string PhoneNumber { get; set; } = string.Empty;
        public VerificationStatus? StatusDriverLicense { get; set; }
    }
}
