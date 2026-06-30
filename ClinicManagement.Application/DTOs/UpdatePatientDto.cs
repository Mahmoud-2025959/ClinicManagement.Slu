using System.ComponentModel.DataAnnotations;

namespace ClinicManagement.Application.DTOs
{
    public class UpdatePatientDto
    {
        [StringLength(10)]
        public string? BloodType { get; set; }
        [Range(0, 300)]
        public decimal Height { get; set; }
        [Range(0, 500)]
        public decimal Weight { get; set; }
        [StringLength(500)]
        public string? Allergies { get; set; }
        [StringLength(1000)]
        public string? MedicalHistory { get; set; }
        [StringLength(100)]
        public string? InsuranceProvider { get; set; }
        [StringLength(50)]
        public string? InsurancePolicyNumber { get; set; }
        [StringLength(100)]
        public string? EmergencyContactName { get; set; }
        [Phone]
        public string? EmergencyContactPhone { get; set; }
    }
}
