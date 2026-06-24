using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ClinicManagement.Application.DTOs
{
    public class AppointmentConfirmationDto
    {
        [Required(ErrorMessage = "Appointment ID is required")]
        public Guid AppointmentId { get; set; }

        [Required(ErrorMessage = "Confirmation method is required")]
        [Display(Name = "Confirmation Method")]
        public string ConfirmationMethod { get; set; } = string.Empty; // Email, SMS, Both

        [Display(Name = "Send Reminder")]
        public bool SendReminder { get; set; } = true;

        [Display(Name = "Reminder Time")]
        [Range(1, 168, ErrorMessage = "Reminder time must be between 1 and 168 hours")]
        public int ReminderHoursBefore { get; set; } = 24;

        [Display(Name = "Custom Message")]
        [StringLength(1000, ErrorMessage = "Custom message cannot exceed 1000 characters")]
        public string? CustomMessage { get; set; }
    }
}
