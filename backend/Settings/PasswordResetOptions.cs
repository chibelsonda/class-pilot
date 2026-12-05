namespace ClassPilot.Api.Settings;

public sealed class PasswordResetOptions
{
    public const string SectionName = "PasswordReset";

    public string PublicOrigin { get; set; } = string.Empty;

    public string Provider { get; set; } = "Disabled";

    public string? ResendApiKey { get; set; }

    public string ResendApiUrl { get; set; } = "https://api.resend.com/emails";

    public string FromEmail { get; set; } = string.Empty;

    public string FromName { get; set; } = "ClassPilot";

    public int SendTimeoutSeconds { get; set; } = 10;

    public string SmtpHost { get; set; } = "127.0.0.1";

    public int SmtpPort { get; set; } = 1025;

    public string? SmtpUsername { get; set; }

    public string? SmtpPassword { get; set; }

    public bool SmtpEnableSsl { get; set; }

    public int TokenLifetimeMinutes { get; set; } = 60;

    public int MinimumResponseMilliseconds { get; set; } = 250;
}
