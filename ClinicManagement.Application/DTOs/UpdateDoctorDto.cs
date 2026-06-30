using System.ComponentModel.DataAnnotations;

namespace ClinicManagement.Application.DTOs
{
    public class UpdateDoctorDto
    {
        [StringLength(50)]
        public string? FirstName { get; set; }
        [StringLength(50)]
        public string? LastName { get; set; }
        [EmailAddress]
        public string? Email { get; set; }
        [Phone]
        public string? PhoneNumber { get; set; }
        [StringLength(200)]
        public string? Address { get; set; }
        public Guid SpecializationId { get; set; }
        [StringLength(50)]
        public string? LicenseNumber { get; set; }
        [StringLength(500)]
        public string? Qualifications { get; set; }
        [Range(0, 50)]
        public int YearsOfExperience { get; set; }
        [StringLength(500)]
        public string? Bio { get; set; }
        [Phone]
        public string? OfficePhone { get; set; }
        public string? OfficeAddress { get; set; }
        public TimeSpan StartTime { get; set; }
        public TimeSpan EndTime { get; set; }
        public string? WorkingDays { get; set; }
        [Range(0, 10000)]
        public decimal ConsultationFee { get; set; }
        public bool IsAvailable { get; set; }
    }
}
