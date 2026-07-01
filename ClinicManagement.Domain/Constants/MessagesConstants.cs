namespace ClinicManagement.Domain.Constants;

public static class LogMessages
{
    public const string UserNotAuthenticated = "User is not authenticated.";
    public const string UserNotFound        = "User not found.";
    public const string UserEmailNotFound   = "User email not found in claims.";
    public const string ClaimNotFound       = "User ID claim not found";
    public const string InvalidGuid         = "User ID claim is not a valid GUID";

    public const string PatientProfileNotFound = "Patient profile not found";
    public const string DoctorProfileNotFound  = "Doctor profile not found";
}
