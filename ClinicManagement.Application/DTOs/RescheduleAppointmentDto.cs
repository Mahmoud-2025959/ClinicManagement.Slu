using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ClinicManagement.Application.DTOs
{
    public class RescheduleAppointmentDto
    {
        [Required(ErrorMessage = "Appointment ID is required")]
        public Guid AppointmentId { get; set; }

        [Required(ErrorMessage = "New date is required")]
        [Display(Name = "New Appointment Date")]
        [DataType(DataType.Date)]
        public DateTime NewAppointmentDate { get; set; }

        [Required(ErrorMessage = "New start time is required")]
        [Display(Name = "New Start Time")]
        [DataType(DataType.Time)]
        public TimeSpan NewStartTime { get; set; }

        [Required(ErrorMessage = "New end time is required")]
        [Display(Name = "New End Time")]
        [DataType(DataType.Time)]
        public TimeSpan NewEndTime { get; set; }

        [Display(Name = "Reschedule Reason")]
        [StringLength(500, ErrorMessage = "Reason cannot exceed 500 characters")]
        public string? RescheduleReason { get; set; }
    }
}
