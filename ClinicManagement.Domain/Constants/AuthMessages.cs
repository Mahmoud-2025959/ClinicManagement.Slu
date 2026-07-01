namespace ClinicManagement.Domain.Constants;

public static class AuthMessages
{
    public const string InvalidCredentials = "Invalid email or password.";
    public const string EmailRequired      = "Email and password are required";
    public const string EmailAlreadyRegistered = "Email already registered";
    public const string PasswordsDoNotMatch    = "Passwords do not match";
    public const string PasswordChanged    = "Password changed successfully";
    public const string RegistrationSuccessful = "Registration successful";
    public const string LoginSuccessful    = "Login successful";
}
