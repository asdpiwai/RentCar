namespace Rentcar.DTOs
{
    public class ResponseManagerDetailsDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Surname { get; set; } = string.Empty;
        public string? Patronymic {  get; set; }
        public DateOnly DateOfBirth { get; set; }
        public string PhoneNumber { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public bool IsBlocked { get; set; } = false;
        public string? BlockReason { get; set; }
        public DateTime CreatedAt { get; set; }
        public string BranchName {  get; set; } = string.Empty;
    }
}
