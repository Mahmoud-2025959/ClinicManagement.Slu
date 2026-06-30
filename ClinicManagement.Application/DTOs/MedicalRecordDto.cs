using System;
using System.ComponentModel.DataAnnotations;

namespace ClinicManagement.Application.DTOs
{
    public class MedicalRecordDto
    {
        public Guid Id { get; set; }

        [Display(Name = "Patient")]
        public Guid PatientId { get; set; }
        public string PatientName { get; set; } = string.Empty;

        [Display(Name = "Doctor")]
        public Guid? DoctorId { get; set; }
        public string DoctorName { get; set; } = string.Empty;

        [Display(Name = "Appointment")]
        public Guid? AppointmentId { get; set; }

        [Display(Name = "Record Date")]
        [DataType(DataType.Date)]
        public DateTime RecordDate { get; set; }

        [Display(Name = "Diagnosis")]
        public string Diagnosis { get; set; } = string.Empty;

        [Display(Name = "Symptoms")]
        public string Symptoms { get; set; } = string.Empty;

        [Display(Name = "Treatment")]
        public string Treatment { get; set; } = string.Empty;

        [Display(Name = "Prescription")]
        public string Prescription { get; set; } = string.Empty;

        [Display(Name = "Notes")]
        public string Notes { get; set; } = string.Empty;

        [Display(Name = "Lab Results")]
        public string LabResults { get; set; } = string.Empty;

        [Display(Name = "Imaging Results")]
        public string ImagingResults { get; set; } = string.Empty;

        [Display(Name = "Temperature")]
        [DisplayFormat(DataFormatString = "{0:F1}°C")]
        public decimal Temperature { get; set; }

        [Display(Name = "Blood Pressure")]
        public string BloodPressureDisplay => $"{BloodPressureSystolic}/{BloodPressureDiastolic}";

        public int BloodPressureSystolic { get; set; }
        public int BloodPressureDiastolic { get; set; }

        [Display(Name = "Heart Rate")]
        [DisplayFormat(DataFormatString = "{0} bpm")]
        public int HeartRate { get; set; }

        [Display(Name = "Follow-up Required")]
        public string FollowUpRequired { get; set; } = string.Empty;

        [Display(Name = "Follow-up Date")]
        [DataType(DataType.Date)]
        public DateTime? FollowUpDate { get; set; }

        [Display(Name = "Created")]
        public DateTime CreatedAt { get; set; }

        [Display(Name = "Last Updated")]
        public DateTime? UpdatedAt { get; set; }

        [Display(Name = "Formatted Date")]
        public string FormattedDate => RecordDate.ToString("MMM dd, yyyy");

        [Display(Name = "Follow-up Status")]
        public string FollowUpBadgeClass => FollowUpRequired switch
        {
            "Yes" => "bg-warning",
            "No" => "bg-success",
            _ => "bg-secondary"
        };
    }
}
