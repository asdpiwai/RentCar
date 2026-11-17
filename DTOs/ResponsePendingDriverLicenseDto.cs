namespace Rentcar.DTOs
{
    public class ResponsePendingDriverLicenseDto
    {
        public int Id { get; set; }
        public string DriverLicenseNumber { get; set; } = string.Empty;
        public DateOnly IssueDate { get; set; }
        public DateOnly ExpirationDate { get; set; }
        public int PersonId { get; set; }
        public DateTime CreatedAt { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Surname { get; set; } = string.Empty;
        public string? Patronymic { get; set; }
    }
}
