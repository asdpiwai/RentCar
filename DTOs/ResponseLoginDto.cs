namespace Rentcar.DTOs
{
    public class ResponseLoginDto
    {
        public string Email { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        public string AccessToken { get; set; } = string.Empty;
    }
}
