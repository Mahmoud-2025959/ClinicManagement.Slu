using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ClinicManagement.Domain.Entities
{
    public class Doctor : BaseEntity
    {
        public string Name { get; set; } = string.Empty;
        [Required]
        [StringLength(100)]
        public string Specialty { get; set; } 

        [Required]
        [StringLength(50)]
        public string LicenseNumber { get; set; }

        public string Qualifications { get; set; } 
        public int YearsOfExperience { get; set; }

        [StringLength(500)]
        public string Bio { get; set; }

        public string OfficePhone { get; set; }
        public string OfficeAddress { get; set; }

        public TimeSpan StartTime { get; set; }
        public TimeSpan EndTime { get; set; }
        public string WorkingDays { get; set; } 

        public decimal ConsultationFee { get; set; }

        public bool IsAvailable { get; set; } = true;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? UpdatedAt { get; set; }

  
        [Required]
        public Guid UserId { get; set; }

        [ForeignKey("UserId")]
        public ApplicationUser User { get; set; }



        // Navigation Properties
        public ICollection<Appointment> Appointments { get; set; }
        public ICollection<DoctorSpecialization> Specializations { get; set; }
        public ICollection<DoctorSchedule> Schedules { get; set; } = new List<DoctorSchedule>();
    }
}
