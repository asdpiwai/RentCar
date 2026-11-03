using System.ComponentModel.DataAnnotations;

namespace Rentcar.DTOs
{
    public class CreateDriverLicenseDto : IValidatableObject
    {
        [Required]
        [StringLength(50)]
        [RegularExpression(@".*\S")]
        public string DriverLicenseNumber { get; set; } = string.Empty;
        public DateOnly IssueDate { get; set; }
        public DateOnly ExpirationDate { get; set; }

        public IEnumerable<ValidationResult> Validate (ValidationContext validationContext)
        {
            var dateNow = DateOnly.FromDateTime(DateTime.UtcNow);
            if (ExpirationDate < dateNow) yield return new ValidationResult("Права уже недействительны", new[] { "ExpirationDate" });
            if (IssueDate > dateNow ) yield return new ValidationResult("Права не могут быть выданы в будущем", new[] { "IssueDate" });
            if (ExpirationDate <= IssueDate) yield return new ValidationResult("Дата окончания действия должна быть строго позже даты выдачи", new[] { "IssueDate", "ExpirationDate" });
        }
    }
}
