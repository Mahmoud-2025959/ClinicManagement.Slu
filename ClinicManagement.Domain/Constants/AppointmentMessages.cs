namespace ClinicManagement.Domain.Constants;

public static class AppointmentMessages
{
    public const string PatientProfileRequired = "Please complete your patient profile before booking an appointment.";
    public const string BookingSuccessful  = "Appointment booked successfully!";
    public const string CancelledSuccess   = "Appointment cancelled successfully!";
    public const string RescheduledSuccess = "Appointment rescheduled successfully!";
    public const string CompletedSuccess   = "Appointment completed successfully!";
    public const string UpdatedSuccess     = "Appointment updated successfully!";
    public const string ConflictSlot       = "This appointment time conflicts with an existing appointment. Please choose another time.";
    public const string SlotNotAvailable   = "This time slot is not available. Please choose another time.";
    public const string SelectPatient      = "Please select a patient.";
    public const string SelectDoctor       = "Please select a doctor.";
    public const string DateNotInPast      = "Appointment date cannot be in the past.";
    public const string EndAfterStart      = "End time must be after start time.";
}
