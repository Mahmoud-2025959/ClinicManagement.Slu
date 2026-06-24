using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ClinicManagement.Domain.Entities
{
    public class MedicalRecord : BaseEntity
    {
        [Required]
        public Guid PatientId { get; set; }

        public Guid? DoctorId { get; set; }
        public Guid? AppointmentId { get; set; }

        [Required]
        public DateTime RecordDate { get; set; } = DateTime.UtcNow;

        [Required]
        [StringLength(200)]
        public string Diagnosis { get; set; }

        [StringLength(1000)]
        public string Symptoms { get; set; }

        [StringLength(1000)]
        public string Treatment { get; set; }

        [StringLength(1000)]
        public string Prescription { get; set; }

        [StringLength(1000)]
        public string Notes { get; set; }

        public string LabResults { get; set; }
        public string ImagingResults { get; set; }

        public decimal Temperature { get; set; }
        public int BloodPressureSystolic { get; set; }
        public int BloodPressureDiastolic { get; set; }
        public int HeartRate { get; set; }

        public string FollowUpRequired { get; set; }
        public DateTime? FollowUpDate { get; set; }

        // Timestamps
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? UpdatedAt { get; set; }

        // Navigation Properties
        [ForeignKey("PatientId")]
        public Patient Patient { get; set; }

        [ForeignKey("DoctorId")]
        public Doctor Doctor { get; set; }

        [ForeignKey("AppointmentId")]
        public Appointment Appointment { get; set; }
    }
}
