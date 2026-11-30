using System.ComponentModel.DataAnnotations;

namespace Rentcar.DTOs
{
    public class CreateCustomerRegistrationDto : IValidatableObject
    {
        [Required]
        [EmailAddress]
        [StringLength(254)]
        public string Email { get; set; } = string.Empty;
        [Required]
        [StringLength(128, MinimumLength = 6)]
        public string Password { get; set; } = string.Empty;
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

        public IEnumerable<ValidationResult> Validate (ValidationContext validationContext)
        {
            var DateNow = DateOnly.FromDateTime(DateTime.UtcNow);
            if (DateOfBirth == default(DateOnly)) yield return new ValidationResult("Укажите дату рождения", new[] { "DateOfBirth" });
            else if (DateOfBirth > DateNow) yield return new ValidationResult("Дата рождения не может быть в будущем", new[] { "DateOfBirth" });
            else if (DateOfBirth.AddYears(21) > DateNow) yield return new ValidationResult("Зарегистрироваться можно только по достижении 21 года", new[] { "DateOfBirth" });
        }
    }
}
