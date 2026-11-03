using Rentcar.Models.Enums;

namespace Rentcar.DTOs
{
    public class ResponseDriverLicenseDto
    {
        public string DriverLicenseNumber { get; set; } = string.Empty;
        public DateOnly IssueDate { get; set; }
        public DateOnly ExpirationDate { get; set; }
        public VerificationStatus Status { get; set; }
        public DateTime? VerificationDate { get; set; }
        public string? RejectionReason { get; set; }
    }
}
