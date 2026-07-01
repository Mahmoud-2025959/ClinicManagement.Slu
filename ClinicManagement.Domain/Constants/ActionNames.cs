namespace ClinicManagement.Domain.Constants;

public static class ActionNames
{
    // Account
    public const string Login          = "Login";
    public const string Logout         = "Logout";
    public const string Register       = "Register";
    public const string ChangePassword = "ChangePassword";
    public const string Profile        = "Profile";
    public const string AccessDenied   = "AccessDenied";

    // Home
    public const string Index   = "Index";
    public const string Privacy = "Privacy";
    public const string Error   = "Error";

    // Patient
    public const string PatientList         = "List";
    public const string PatientCreate       = "Create";
    public const string PatientEdit         = "Edit";
    public const string PatientDetails      = "Details";
    public const string PatientDelete       = "Delete";
    public const string PatientProfile      = "Profile";
    public const string PatientSearch       = "Search";
    public const string PatientBook         = "Book";
    public const string PatientCreateProfile = "CreateProfile";

    // Doctor
    public const string DoctorList      = "List";
    public const string DoctorCreate    = "Create";
    public const string DoctorEdit      = "Edit";
    public const string DoctorDetails   = "Details";
    public const string DoctorDelete    = "Delete";
    public const string DoctorProfile   = "Profile";
    public const string DoctorSearch    = "Search";
    public const string DoctorAvailable = "Available";

    // Appointment
    public const string Book            = "Book";
    public const string MyAppointments  = "MyAppointments";
    public const string Today           = "Today";
    public const string All             = "All";
    public const string Cancel          = "Cancel";
    public const string Reschedule      = "Reschedule";
    public const string Complete        = "Complete";
    public const string AppointmentDetails = "Details";
    public const string Manage          = "Manage";
    public const string AppointmentEdit = "Edit";
    public const string Statistics      = "Statistics";
    public const string AvailableSlots  = "AvailableSlots";

    // MedicalRecord
    public const string MedicalRecordIndex   = "Index";
    public const string MedicalRecordCreate  = "Create";
    public const string MedicalRecordEdit    = "Edit";
    public const string MedicalRecordDetails = "Details";
    public const string MedicalRecordDelete  = "Delete";

    // Secretary
    public const string SecretaryDashboard       = "Dashboard";
    public const string NewAppointment            = "NewAppointment";
    public const string AppointmentList           = "AppointmentList";
    public const string CancelAppointment         = "CancelAppointment";
    public const string GetAvailableSlots         = "GetAvailableSlots";
}
