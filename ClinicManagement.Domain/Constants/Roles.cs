namespace ClinicManagement.Domain.Constants;

public static class Roles
{
    public const string Admin     = "Admin";
    public const string Doctor    = "Doctor";
    public const string Patient   = "Patient";
    public const string Secretary = "Secretary";

    // Combined role strings for [Authorize(Roles = "...")]
    public const string AdminDoctor            = "Admin,Doctor";
    public const string AdminPatient           = "Admin,Patient";
    public const string AdminSecretary         = "Admin,Secretary";
    public const string AdminDoctorPatient     = "Admin,Doctor,Patient";
    public const string AdminSecretaryPatient  = "Admin,Secretary,Patient";
    public const string AdminSecretaryDoctor   = "Admin,Secretary,Doctor";
    public const string AdminSecretaryDoctorPatient = "Admin,Secretary,Doctor,Patient";
    public const string DoctorPatient          = "Doctor,Patient";

    public static readonly string[] All = { Admin, Doctor, Patient, Secretary };
}
