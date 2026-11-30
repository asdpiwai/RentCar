using System.ComponentModel.DataAnnotations;

namespace Rentcar.DTOs
{
    public class CreateManagerDto : IValidatableObject
    {
        [Required]
        [StringLength(100)]
        [RegularExpression(@".*\S")]
        public string Name { get; set; } = string.Empty;
        [Required]
        [StringLength(100)]
        [RegularExpression(@".*\S")]
        public string Surname { get; set; } = string.Empty;
        [StringLength(100)]
        [RegularExpression(@".*\S")]
        public string? Patronymic { get; set; }
        public DateOnly DateOfBirth { get; set; }
        [Required]
        [StringLength(16)]
        [RegularExpression(@"^\+[1-9]\d{7,14}$")]
        public string PhoneNumber { get; set; } = string.Empty;
        [Required]
        [EmailAddress]
        [StringLength(254)]
        public string Email { get; set; } = string.Empty;
        [Required]
        [StringLength(128, MinimumLength = 6)]
        public string Password { get; set; } = string.Empty;
        [Range(1, int.MaxValue)]
        public int BranchId { get; set; }

        public IEnumerable<ValidationResult> Validate (ValidationContext validationContext)
        {
            var dateNow = DateOnly.FromDateTime(DateTime.UtcNow);
            if (DateOfBirth == default(DateOnly)) yield return new ValidationResult("Укажите дату рождения", new[] { "DateOfBirth" });
            else if (DateOfBirth > dateNow) yield return new ValidationResult("Дата рождения не может быть в будущем", new[] { "DateOfBirth" });
            else if (DateOfBirth.AddYears(18) > dateNow) yield return new ValidationResult("Менеджеру должно быть не менее 18 лет", new[] { "DateOfBirth" });
        }
    }

}

