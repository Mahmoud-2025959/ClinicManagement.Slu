namespace ClinicManagement.Domain.Constants;

public static class Policies
{
    public const string AdminOnly         = "AdminOnly";
    public const string DoctorOnly        = "DoctorOnly";
    public const string PatientOnly       = "PatientOnly";
    public const string SecretaryOnly     = "SecretaryOnly";
    public const string AdminOrDoctor     = "AdminOrDoctor";
    public const string StaffOnly         = "StaffOnly";

    public const string PatientViewAll    = "Patient.ViewAll";
    public const string PatientCreate     = "Patient.Create";
    public const string PatientEdit       = "Patient.Edit";
    public const string PatientViewProfile = "Patient.ViewProfile";
    public const string PatientDelete     = "Patient.Delete";
    public const string PatientManage     = "Patient.Manage";

    public const string AppointmentViewAll  = "Appointment.ViewAll";
    public const string AppointmentCreate   = "Appointment.Create";
    public const string AppointmentViewMy   = "Appointment.ViewMy";
    public const string AppointmentEdit     = "Appointment.Edit";
    public const string AppointmentCancel   = "Appointment.Cancel";
    public const string AppointmentManage   = "Appointment.Manage";

    public const string DoctorViewAll    = "Doctor.ViewAll";
    public const string DoctorCreate     = "Doctor.Create";
    public const string DoctorEdit       = "Doctor.Edit";
    public const string DoctorViewProfile = "Doctor.ViewProfile";
    public const string DoctorManage     = "Doctor.Manage";

    public const string MedicalRecordView   = "MedicalRecord.View";
    public const string MedicalRecordCreate = "MedicalRecord.Create";
    public const string MedicalRecordEdit   = "MedicalRecord.Edit";
    public const string MedicalRecordManage = "MedicalRecord.Manage";

    public const string CanViewReports   = "CanViewReports";
    public const string CanManageUsers   = "CanManageUsers";
    public const string CanAccessAdmin   = "CanAccessAdmin";
}
