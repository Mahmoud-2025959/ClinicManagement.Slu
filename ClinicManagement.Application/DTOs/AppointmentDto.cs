using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ClinicManagement.Application.DTOs
{
    public class AppointmentDto
    {

        public Guid Id { get; set; }

        [Display(Name = "Appointment Number")]
        public string AppointmentNumber { get; set; } = string.Empty;

        [Display(Name = "Patient Name")]
        public string PatientName { get; set; } = string.Empty;

        public Guid PatientId { get; set; }

        [Display(Name = "Patient Email")]
        public string PatientEmail { get; set; } = string.Empty;

        [Display(Name = "Patient Phone")]
        public string PatientPhone { get; set; } = string.Empty;

        [Display(Name = "Doctor Name")]
        public string DoctorName { get; set; } = string.Empty;

        public Guid DoctorId { get; set; }

        [Display(Name = "Doctor Specialty")]
        public string DoctorSpecialty { get; set; } = string.Empty;

        [Display(Name = "Appointment Date")]
        [DataType(DataType.Date)]
        public DateTime AppointmentDate { get; set; }

        [Display(Name = "Start Time")]
        [DataType(DataType.Time)]
        public TimeSpan StartTime { get; set; }

        [Display(Name = "End Time")]
        [DataType(DataType.Time)]
        public TimeSpan EndTime { get; set; }

        [Display(Name = "Duration")]
        public TimeSpan Duration => EndTime - StartTime;

        [Display(Name = "Appointment Type")]
        public string AppointmentType { get; set; } = string.Empty;

        [Display(Name = "Status")]
        public string Status { get; set; } = string.Empty;

        [Display(Name = "Description")]
        public string? Description { get; set; }

        [Display(Name = "Reason")]
        public string? Reason { get; set; }

        [Display(Name = "Notes")]
        public string? Notes { get; set; }

        [Display(Name = "Cancellation Reason")]
        public string? CancellationReason { get; set; }

        [Display(Name = "Is Cancelled")]
        public bool IsCancelled { get; set; }

        [Display(Name = "Is Completed")]
        public bool IsCompleted { get; set; }

        [Display(Name = "Fee")]
        [DataType(DataType.Currency)]
        public decimal Fee { get; set; }

        [Display(Name = "Payment Status")]
        public string PaymentStatus { get; set; } = string.Empty;

        [Display(Name = "Created Date")]
        public DateTime CreatedDate { get; set; }

        [Display(Name = "Last Modified")]
        public DateTime? LastModifiedDate { get; set; }

        [Display(Name = "Created By")]
        public string? CreatedBy { get; set; }

        // Doctor Information for display
        [Display(Name = "Doctor Specialization")]
        public string DoctorSpecialization { get; set; } = string.Empty;

        [Display(Name = "Doctor Contact")]
        public string DoctorContact { get; set; } = string.Empty;

        // Patient Information for display
        [Display(Name = "Patient Age")]
        public int PatientAge { get; set; }

        [Display(Name = "Patient Gender")]
        public string PatientGender { get; set; } = string.Empty;

        [Display(Name = "Patient Address")]
        public string PatientAddress { get; set; } = string.Empty;

        // Formatting properties for display
        [Display(Name = "Formatted Time")]
        public string FormattedTime => $"{StartTime:hh\\:mm} - {EndTime:hh\\:mm}";

        [Display(Name = "Formatted Date")]
        public string FormattedDate => AppointmentDate.ToString("dddd, MMMM dd, yyyy");

        [Display(Name = "Formatted Fee")]
        public string FormattedFee => Fee.ToString("C");

        [Display(Name = "Status Badge Class")]
        public string StatusBadgeClass => Status switch
        {
            "Scheduled" => "bg-primary",
            "Completed" => "bg-success",
            "Cancelled" => "bg-danger",
            "NoShow" => "bg-warning",
            _ => "bg-secondary"
        };

        [Display(Name = "Status Icon")]
        public string StatusIcon => Status switch
        {
            "Scheduled" => "fa-clock",
            "Completed" => "fa-check",
            "Cancelled" => "fa-times",
            "NoShow" => "fa-user-slash",
            _ => "fa-info-circle"
        };

        [Display(Name = "Payment Status Badge Class")]
        public string PaymentStatusBadgeClass => PaymentStatus switch
        {
            "Paid" => "bg-success",
            "Pending" => "bg-warning",
            "Refunded" => "bg-info",
            _ => "bg-secondary"
        };

        [Display(Name = "Payment Status Icon")]
        public string PaymentStatusIcon => PaymentStatus switch
        {
            "Paid" => "fa-check-circle",
            "Pending" => "fa-clock",
            "Refunded" => "fa-undo",
            _ => "fa-question-circle"
        };
    }
}



