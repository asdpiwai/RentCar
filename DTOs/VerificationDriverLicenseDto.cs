using Rentcar.Models.Enums;
using System.ComponentModel.DataAnnotations;

namespace Rentcar.DTOs
{
    public class VerificationDriverLicenseDto : IValidatableObject
    {
        public VerificationStatus Status { get; set; }
        [StringLength(1000)]
        public string? RejectionReason { get; set; }

        public IEnumerable<ValidationResult> Validate (ValidationContext validationContext)
        {
            if (!(Status == VerificationStatus.Approved || Status == VerificationStatus.Rejected)) yield return new ValidationResult("Недопустимое решение менеджера", new[] { "Status" });
            if (Status == VerificationStatus.Approved && RejectionReason != null) yield return new ValidationResult("При подтверждении причина отклонения не должна указываться", new[] { "Status", "RejectionReason" });
            if (Status == VerificationStatus.Rejected && string.IsNullOrWhiteSpace(RejectionReason)) yield return new ValidationResult("При отклонении необходимо указать причину отклонения", new[] { "Status", "RejectionReason" });
        }
    }
}
