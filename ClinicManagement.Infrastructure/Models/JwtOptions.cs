using System.ComponentModel.DataAnnotations;

namespace ClinicManagement.Infrastructure.Models
{
    public class JwtOptions
    {
        [Required(ErrorMessage = "JWT Issuer is required")]
        public string Issuer { get; set; }

        [Required(ErrorMessage = "JWT Audience is required")]
        public string Audience { get; set; }

        [Range(1, 1440, ErrorMessage = "DurationInMinutes must be between 1 and 1440")]
        public int DurationInMinutes { get; set; }

        [Required(ErrorMessage = "JWT SigningKey is required. Set it via User Secrets: dotnet user-secrets set \"Jwt:SigningKey\" \"<your-key>\"")]
        public string SigningKey { get; set; }

        [Range(1, 365, ErrorMessage = "RefreshTokenExpiryDays must be between 1 and 365")]
        public int RefreshTokenExpiryDays { get; set; }
    }
}
