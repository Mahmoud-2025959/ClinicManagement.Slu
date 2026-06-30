using System;
using System.ComponentModel.DataAnnotations;

namespace ClinicManagement.Application.DTOs
{
    public class CreateMedicalRecordDto
    {
        [Required(ErrorMessage = "Patient is required")]
        public Guid PatientId { get; set; }

        public Guid? DoctorId { get; set; }
        public Guid? AppointmentId { get; set; }

        [Required(ErrorMessage = "Record date is required")]
        [DataType(DataType.Date)]
        public DateTime RecordDate { get; set; } = DateTime.Today;

        [Required(ErrorMessage = "Diagnosis is required")]
        [StringLength(200, ErrorMessage = "Diagnosis cannot exceed 200 characters")]
        public string Diagnosis { get; set; } = string.Empty;

        [StringLength(1000, ErrorMessage = "Symptoms cannot exceed 1000 characters")]
        public string? Symptoms { get; set; }

        [StringLength(1000, ErrorMessage = "Treatment cannot exceed 1000 characters")]
        public string? Treatment { get; set; }

        [StringLength(1000, ErrorMessage = "Prescription cannot exceed 1000 characters")]
        public string? Prescription { get; set; }

        [StringLength(1000, ErrorMessage = "Notes cannot exceed 1000 characters")]
        public string? Notes { get; set; }

        public string? LabResults { get; set; }
        public string? ImagingResults { get; set; }

        [Range(34, 42, ErrorMessage = "Temperature must be between 34 and 42")]
        public decimal Temperature { get; set; }

        [Range(60, 250, ErrorMessage = "Systolic must be between 60 and 250")]
        public int BloodPressureSystolic { get; set; }

        [Range(30, 150, ErrorMessage = "Diastolic must be between 30 and 150")]
        public int BloodPressureDiastolic { get; set; }

        [Range(30, 250, ErrorMessage = "Heart rate must be between 30 and 250")]
        public int HeartRate { get; set; }

        public string FollowUpRequired { get; set; } = "No";

        [DataType(DataType.Date)]
        public DateTime? FollowUpDate { get; set; }
    }
}
