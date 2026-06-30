using System.ComponentModel.DataAnnotations;

namespace ClinicManagement.Application.DTOs
{
    public class CreateDoctorDto
    {
        [Required(ErrorMessage = "Full name is required")]
        [StringLength(100, ErrorMessage = "Name cannot exceed 100 characters")]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "Specialization is required")]
        public Guid SpecializationId { get; set; }

        [Required(ErrorMessage = "License number is required")]
        [StringLength(50, ErrorMessage = "License number cannot exceed 50 characters")]
        public string LicenseNumber { get; set; }

        [Required(ErrorMessage = "Qualifications are required")]
        public string Qualifications { get; set; }

        [Required(ErrorMessage = "Years of experience is required")]
        [Range(0, 50, ErrorMessage = "Years of experience must be between 0 and 50")]
        public int YearsOfExperience { get; set; }

        [StringLength(500, ErrorMessage = "Bio cannot exceed 500 characters")]
        public string Bio { get; set; }

        [Required(ErrorMessage = "Office phone is required")]
        [Phone(ErrorMessage = "Invalid phone number format")]
        public string OfficePhone { get; set; }

        [Required(ErrorMessage = "Office address is required")]
        public string OfficeAddress { get; set; }

        // ⚠️ غير من TimeSpan لـ string
        [Required(ErrorMessage = "Start time is required")]
        public string StartTime { get; set; }

        [Required(ErrorMessage = "End time is required")]
        public string EndTime { get; set; }

        [Required(ErrorMessage = "Working days are required")]
        public string WorkingDays { get; set; }

        [Required(ErrorMessage = "Consultation fee is required")]
        [Range(0, 10000, ErrorMessage = "Consultation fee must be between 0 and 10000")]
        public decimal ConsultationFee { get; set; }

        public bool IsAvailable { get; set; } = true;

        [Required(ErrorMessage = "Email is required")]
        [EmailAddress(ErrorMessage = "Invalid email format")]
        public string Email { get; set; }

        [Required(ErrorMessage = "Password is required")]
        [MinLength(6, ErrorMessage = "Password must be at least 6 characters")]
        public string Password { get; set; }

        [Required(ErrorMessage = "Please confirm password")]
        [Compare("Password", ErrorMessage = "Passwords do not match")]
        public string ConfirmPassword { get; set; }
    }
}