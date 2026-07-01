namespace ClinicManagement.Domain.Constants;

public static class PatientMessages
{
    public const string ProfileCreated        = "Patient profile created successfully!";
    public const string ProfileUpdated        = "Patient profile updated successfully!";
    public const string ProfileAlreadyExists  = "You already have a patient profile.";
    public const string ProfileRequired       = "Please create your patient profile first.";
    public const string ProfileCreatedBooking = "Profile created successfully! You can now book appointments.";
    public const string DeletedSuccess        = "Patient deleted successfully!";
    public const string NotAuthorized         = "You are not authorized to view this patient.";
    public const string NotFound              = "Patient not found.";
    public const string AdminInfo             = "You are logged in as Administrator. Use patient management features to view patient data.";
    public const string DoctorInfo            = "You are logged in as Doctor. Use the doctor profile to manage your information.";
    public const string EnterSearchTerm       = "Please enter a search term.";
}
