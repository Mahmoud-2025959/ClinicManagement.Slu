using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using ClinicManagement.Domain.Constants;
using ClinicManagement.Domain.Enums;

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

        public AppointmentType AppointmentType { get; set; } = Enums.AppointmentType.GeneralCheckup;

        public string? Description { get; set; }

        public string? Reason { get; set; }

        public string? Notes { get; set; }

        public AppointmentStatus Status { get; set; } = AppointmentStatus.Scheduled;

        public string? CancellationReason { get; set; }

        public bool IsCancelled { get; set; } = false;

        public bool IsCompleted { get; set; } = false;

        public decimal Fee { get; set; }

        public string PaymentStatus { get; set; } = "Pending";

        public DateTime CreatedDate { get; set; }

        public DateTime? LastModifiedDate { get; set; }

        public string? CreatedBy { get; set; }

        public virtual Patient Patient { get; set; } = null!;
        public virtual Doctor Doctor { get; set; } = null!;
        public ICollection<MedicalRecord> MedicalRecords { get; set; } = new List<MedicalRecord>();
        public string? RescheduleReason { get; set; }
        public string RescheduleHistory { get; set; } = string.Empty;

        public void Cancel(string reason)
        {
            if (IsCompleted)
                throw new InvalidOperationException(ExceptionMessages.CantCancelCompletedEntity);

            if (IsCancelled)
                throw new InvalidOperationException(ExceptionMessages.AlreadyCancelledEntity);

            Status = AppointmentStatus.Cancelled;
            IsCancelled = true;
            CancellationReason = reason;
            LastModifiedDate = DateTime.UtcNow;
        }

        public void Complete()
        {
            if (IsCancelled)
                throw new InvalidOperationException(ExceptionMessages.CantCompleteCancelledEntity);

            if (IsCompleted)
                throw new InvalidOperationException(ExceptionMessages.AlreadyCompletedEntity);

            Status = AppointmentStatus.Completed;
            IsCompleted = true;
            LastModifiedDate = DateTime.UtcNow;
        }

        public void MarkAsNoShow()
        {
            if (IsCompleted)
                throw new InvalidOperationException(ExceptionMessages.CantMarkCompletedAsNoShow);

            if (IsCancelled)
                throw new InvalidOperationException(ExceptionMessages.CantMarkCancelledAsNoShow);

            Status = AppointmentStatus.NoShow;
            LastModifiedDate = DateTime.UtcNow;
        }

        public void UpdatePaymentStatus(string status)
        {
            if (!new[] { "Pending", "Paid", "Refunded" }.Contains(status))
                throw new ArgumentException(ExceptionMessages.InvalidPaymentStatus);

            PaymentStatus = status;
            LastModifiedDate = DateTime.UtcNow;
        }
    }
}
