namespace ClinicManagement.Domain.Constants;

public static class ExceptionMessages
{
    // Auth
    public const string UserNotAuthenticated   = "User is not authenticated.";
    public const string UserNotFound           = "User not found.";
    public const string UserEmailNotFound      = "User email not found in claims.";
    public const string NotAuthenticatedShort  = "User not authenticated";
    public const string EmailPasswordRequired  = "Email and password are required";

    // Profile
    public const string PatientProfileNotFound  = "Patient profile not found";
    public const string PatientProfileExists    = "Patient profile already exists";
    public const string PatientExistsForUser    = "Patient profile already exists for this user";
    public const string PatientExistsForEmail   = "Patient profile already exists for this email";
    public const string DoctorProfileNotFound   = "Doctor profile not found";
    public const string MedicalRecordNotFound   = "Medical record not found.";
    public const string AppointmentNotFound     = "Appointment not found";

    public const string PatientNotFound           = "Patient not found.";
    public const string PatientProfileRequired    = "Patient profile not found. Please complete your profile first.";
    public const string BookOwnAppointment        = "You can only book appointments for yourself.";
    public const string SelectedSlotNotAvailable  = "The selected time slot is not available.";
    public const string SlotNotAvailableDifferent = "The requested time slot is not available. Please choose a different time.";

    // Appointment validation
    public const string SlotNotAvailable        = "This time slot is not available. Please choose another time.";
    public const string SlotNotAvailableShort   = "The requested time slot is no longer available.";
    public const string DateNotInPast           = "Appointment date cannot be in the past.";
    public const string EndAfterStart           = "End time must be after start time.";
    public const string CantCancelPast          = "Cannot cancel past appointments.";
    public const string AlreadyCancelled        = "Appointment is already cancelled.";
    public const string CantCancelCompleted     = "Cannot cancel completed appointments.";
    public const string AlreadyCompleted            = "Appointment is already completed.";
    public const string CantCompleteCancelled        = "Cannot complete cancelled appointments.";
    public const string CantCancelCompletedEntity     = "Cannot cancel a completed appointment";
    public const string CantCompleteCancelledEntity   = "Cannot complete a cancelled appointment";
    public const string CantMarkCompletedAsNoShow     = "Cannot mark completed appointment as no-show";
    public const string CantMarkCancelledAsNoShow     = "Cannot mark cancelled appointment as no-show";
    public const string AlreadyCancelledEntity        = "Appointment is already cancelled";
    public const string AlreadyCompletedEntity        = "Appointment is already completed";
    public const string InvalidPaymentStatus          = "Invalid payment status";
    public const string CantRescheduleCancelled   = "Cannot reschedule a cancelled appointment";
    public const string CantRescheduleCompleted   = "Cannot reschedule a completed appointment";
    public const string NoViewStatistics          = "You don't have permission to view statistics.";
    public const string NoFilterPermission        = "You don't have permission to filter appointments.";
    public const string NoViewSlotsPermission     = "You don't have permission to view available slots.";
    public const string InvalidCredentials        = "Invalid credentials";
    public const string InvalidRefreshToken       = "Invalid refresh token";

    // Permissions
    public const string ViewOwnProfile     = "You can only view your own patient profile";
    public const string UpdateOwnProfile   = "You can only update your own patient profile";
    public const string NoPermission       = "You don't have permission to view all patients";
    public const string AdminOnlyDelete    = "Only administrators can delete patient profiles";
    public const string AdminCreateDoctor  = "Only administrators can create doctor profiles";
    public const string AdminDeleteDoctor  = "Only administrators can delete doctor profiles";
    public const string AdminViewCount     = "Only administrators can view total doctors count";
    public const string AdminOrSecretaryViewCount = "Only administrators or secretaries can view total patients count";
    public const string AdminOrSecretaryQuickCreate = "Only administrators or secretaries can quick-create patient profiles";
    public const string NoAppointmentPermission     = "You don't have permission to create appointments.";
    public const string NoUpdatePermission          = "You don't have permission to update appointments.";
    public const string NoViewAllPermission         = "You don't have permission to view all appointments.";
    public const string NoViewTodayPermission       = "You don't have permission to view today's appointments.";
    public const string NoCompletePermission        = "You don't have permission to complete appointments.";
    public const string CompleteOwnOnly            = "You can only complete your own appointments.";
    public const string NoViewAppointment           = "You don't have permission to view this appointment.";
    public const string NoCancelPermission          = "You don't have permission to cancel this appointment.";
    public const string DoctorOnlyAccess            = "Only doctors can access doctor profile";
    public const string DoctorViewOwn               = "You can only view your own doctor profile";
    public const string DoctorUpdateOwn             = "You can only update your own doctor profile";
    public const string SearchMinLength             = "Search term must be at least 2 characters long";
    public const string NoSearchPermission          = "You don't have permission to search patients";
    public const string SpecializationEmpty         = "Specialization cannot be empty";
    public const string CannotSearchPast            = "Cannot search for available doctors in the past";

    // Generic errors
    public const string ErrorRetrievingYourPatientData = "An error occurred while retrieving your patient data";
    public const string ErrorRetrievingYourDoctorData  = "An error occurred while retrieving your doctor data";
    public const string ErrorRetrievingUser      = "Error retrieving user information.";
    public const string ErrorRetrievingPatient   = "An error occurred while retrieving patient data";
    public const string ErrorRetrievingPatients  = "An error occurred while retrieving patients data";
    public const string ErrorRetrievingDoctor    = "An error occurred while retrieving doctor data";
    public const string ErrorRetrievingAppointment = "An error occurred while retrieving appointment.";
    public const string ErrorRetrievingAppointments = "An error occurred while retrieving appointments.";
    public const string ErrorRetrievingMyAppointments = "An error occurred while retrieving your appointments.";
    public const string ErrorRetrievingTodayAppointments = "An error occurred while retrieving today's appointments.";
    public const string ErrorCreatingAppointment = "An error occurred while creating appointment. Please try again.";
    public const string ErrorUpdatingAppointment = "An error occurred while updating appointment.";
    public const string ErrorCancellingAppointment = "An error occurred while cancelling appointment.";
    public const string ErrorCompletingAppointment = "An error occurred while completing appointment.";
    public const string ErrorReschedulingAppointment = "An error occurred while rescheduling appointment.";
    public const string ErrorCreatingProfile     = "An error occurred while creating patient profile";
    public const string ErrorCreatingAutoProfile = "Failed to create automatic patient profile";
    public const string ErrorUpdatingProfile     = "An error occurred while updating patient profile";
    public const string ErrorDeletingProfile     = "An error occurred while deleting patient profile";
    public const string ErrorSearchingPatients   = "An error occurred while searching patients";
    public const string ErrorRetrievingPatientCount = "An error occurred while retrieving patients count";
    public const string ErrorQuickCreatingProfile = "An error occurred while quick-creating the patient profile.";
    public const string SelectPatientForAppointment = "Please select a patient for the appointment.";
    public const string PatientProfileRequiredForBooking = "Patient profile not found. Please complete your profile before booking an appointment.";
    public const string ErrorDeletingPatient = "An error occurred while deleting the patient.";
    public const string ErrorCreatingDoctor      = "An error occurred while creating doctor profile";
    public const string ErrorUpdatingDoctor      = "An error occurred while updating doctor profile";
    public const string ErrorDeletingDoctor      = "An error occurred while deleting doctor profile";
    public const string ErrorSearchingDoctors    = "An error occurred while searching doctors by specialization";
    public const string ErrorRetrievingAvailableDoctors = "An error occurred while retrieving available doctors";
    public const string ErrorRetrievingDoctorCount = "An error occurred while retrieving doctors count";
    public const string ErrorCheckingSlot        = "An error occurred while checking time slot availability.";
    public const string ErrorRetrievingUpcoming       = "An error occurred while retrieving upcoming appointments.";
    public const string ErrorRetrievingStatistics      = "An error occurred while retrieving appointment statistics.";
    public const string ErrorRetrievingFilteredAppts   = "An error occurred while retrieving filtered appointments.";
    public const string ErrorCheckingAvailability      = "An error occurred while checking availability.";
    public const string ErrorRetrievingAvailableSlots  = "An error occurred while retrieving available time slots.";
    public const string ErrorRegisteringUser           = "Email already registered";
}
