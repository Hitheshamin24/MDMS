namespace MDMS.Application.DTOs.Auth;

public class AuthSessionResult
{
    public LoginResponse LoginResponse { get; set; } = new();

    // Internal result for the API controller.
    // Never return this value in the JSON response.
    public string RefreshToken { get; set; } = string.Empty;
}