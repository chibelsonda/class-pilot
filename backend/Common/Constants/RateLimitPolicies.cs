namespace ClassPilot.Api.Common.Constants;

public static class RateLimitPolicies
{
    public const string ApiRead = "api-read";
    public const string AuthLogin = "auth-login";
    public const string AuthRegister = "auth-register";
    public const string AuthRefresh = "auth-refresh";
    public const string AuthLogout = "auth-logout";

    public const int ApiRequestsPerMinute = 120;
    public const int LoginAttemptsPerMinute = 5;
    public const int RegistrationAttemptsPerMinute = 5;
    public const int RefreshAttemptsPerMinute = 30;
    public const int LogoutRequestsPerMinute = 30;
}
