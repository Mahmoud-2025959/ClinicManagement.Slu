using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ClinicManagement.Domain.Entities
{
    public class Appointment : BaseEntity
    {
        [Required]
        public string AppointmentNumber { get; set; } = string.Empty;

        [Required]
        [ForeignKey(nameof(Patient))]
        public Guid PatientId { get; set; }

        [Required]
        [ForeignKey(nameof(Doctor))]
        public Guid DoctorId { get; set; }

        [Required]
        public DateTime AppointmentDate { get; set; }

        [Required]
        public TimeSpan StartTime { get; set; }

        [Required]
        public TimeSpan EndTime { get; set; }

        public string AppointmentType { get; set; } = "General Checkup";

        public string? Description { get; set; }

        public string? Reason { get; set; }

        public string? Notes { get; set; }

        public string Status { get; set; } = "Scheduled"; // Scheduled, Completed, Cancelled, NoShow

        public string? CancellationReason { get; set; }

        public bool IsCancelled { get; set; } = false;

        public bool IsCompleted { get; set; } = false;

        public decimal Fee { get; set; }

        public string PaymentStatus { get; set; } = "Pending"; // Pending, Paid, Refunded

        public DateTime CreatedDate { get; set; }

        public DateTime? LastModifiedDate { get; set; }

        public string? CreatedBy { get; set; }

        // Navigation properties
        public virtual Patient Patient { get; set; } = null!;
        public virtual Doctor Doctor { get; set; } = null!;
        public ICollection<MedicalRecord> MedicalRecords { get; set; } = new List<MedicalRecord>();
        public string? RescheduleReason { get; set; }
        public string RescheduleHistory { get; set; }

        // Business methods
        public void Cancel(string reason)
        {
            if (IsCompleted)
                throw new InvalidOperationException("Cannot cancel a completed appointment");

            if (IsCancelled)
                throw new InvalidOperationException("Appointment is already cancelled");

            Status = "Cancelled";
            IsCancelled = true;
            CancellationReason = reason;
            LastModifiedDate = DateTime.UtcNow;
        }

        public void Complete()
        {
            if (IsCancelled)
                throw new InvalidOperationException("Cannot complete a cancelled appointment");

            if (IsCompleted)
                throw new InvalidOperationException("Appointment is already completed");

            Status = "Completed";
            IsCompleted = true;
            LastModifiedDate = DateTime.UtcNow;
        }

        public void MarkAsNoShow()
        {
            if (IsCompleted)
                throw new InvalidOperationException("Cannot mark completed appointment as no-show");

            if (IsCancelled)
                throw new InvalidOperationException("Cannot mark cancelled appointment as no-show");

            Status = "NoShow";
            LastModifiedDate = DateTime.UtcNow;
        }

        public void UpdatePaymentStatus(string status)
        {
            if (!new[] { "Pending", "Paid", "Refunded" }.Contains(status))
                throw new ArgumentException("Invalid payment status");

            PaymentStatus = status;
            LastModifiedDate = DateTime.UtcNow;
        }
    }
}
