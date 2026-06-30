using ClinicManagement.Domain.Enums;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ClinicManagement.Application.DTOs
{
    public class AppointmentFilterDto
    {
        [Display(Name = "Start Date")]
        [DataType(DataType.Date)]
        public DateTime? StartDate { get; set; }

        [Display(Name = "End Date")]
        [DataType(DataType.Date)]
        public DateTime? EndDate { get; set; }

        [Display(Name = "Doctor")]
        public Guid? DoctorId { get; set; }

        [Display(Name = "Patient")]
        public Guid? PatientId { get; set; }

        [Display(Name = "Status")]
        public string? Status { get; set; }

        [Display(Name = "Appointment Type")]
        public AppointmentType? AppointmentType { get; set; }
    }

    public class CancelAppointmentDtoo
    {
        [Required(ErrorMessage = "Cancellation reason is required")]
        [Display(Name = "Cancellation Reason")]
        [StringLength(500, ErrorMessage = "Reason cannot exceed 500 characters")]
        public string CancellationReason { get; set; } = string.Empty;
    }

    public class AppointmentSlotDto
    {
        public Guid DoctorId { get; set; }
        public string DoctorName { get; set; } = string.Empty;
        public DateTime Date { get; set; }
        public TimeSpan StartTime { get; set; }
        public TimeSpan EndTime { get; set; }
        public bool IsAvailable { get; set; }
        public Guid? BookedAppointmentId { get; set; }
        public string? BookedPatientName { get; set; }
    }

   
}
