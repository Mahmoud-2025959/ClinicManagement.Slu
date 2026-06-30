using ClinicManagement.Domain.Enums;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ClinicManagement.Application.DTOs
{
    public class AppointmentBulkCreateDto
    {
        [Required(ErrorMessage = "Doctor ID is required")]
        public Guid DoctorId { get; set; }

        [Required(ErrorMessage = "Start date is required")]
        [DataType(DataType.Date)]
        public DateTime StartDate { get; set; }

        [Required(ErrorMessage = "End date is required")]
        [DataType(DataType.Date)]
        public DateTime EndDate { get; set; }

        [Display(Name = "Days of Week")]
        public List<DayOfWeek> DaysOfWeek { get; set; } = new List<DayOfWeek>();

        [Required(ErrorMessage = "Start time is required")]
        [DataType(DataType.Time)]
        public TimeSpan StartTime { get; set; }

        [Required(ErrorMessage = "End time is required")]
        [DataType(DataType.Time)]
        public TimeSpan EndTime { get; set; }

        [Display(Name = "Appointment Type")]
        public AppointmentType AppointmentType { get; set; } = Domain.Enums.AppointmentType.GeneralCheckup;

        [Display(Name = "Slot Duration")]
        [Range(15, 120, ErrorMessage = "Slot duration must be between 15 and 120 minutes")]
        public int SlotDuration { get; set; } = 30;

        [Display(Name = "Break Between Slots")]
        [Range(0, 60, ErrorMessage = "Break duration must be between 0 and 60 minutes")]
        public int BreakBetweenSlots { get; set; } = 5;
    }
}
