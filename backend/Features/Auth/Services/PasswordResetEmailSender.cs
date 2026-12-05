using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Net.Mail;
using System.Security.Cryptography;
using System.Text;
using ClassPilot.Api.Common.Email;
using ClassPilot.Api.Settings;
using Microsoft.Extensions.Options;

namespace ClassPilot.Api.Features.Auth.Services;

public sealed record PasswordResetEmail(
    string RecipientEmail,
    string ResetUrl,
    DateTime ExpiresAt);

public interface IPasswordResetEmailSender
{
    Task SendAsync(PasswordResetEmail email, CancellationToken cancellationToken);
}

// Production intentionally does not claim delivery until a real provider is wired in.
// Test infrastructure can replace this service with a capturing sender.
public sealed class DisabledPasswordResetEmailSender : IPasswordResetEmailSender
{
    public Task SendAsync(PasswordResetEmail email, CancellationToken cancellationToken)
    {
        _ = email;
        return Task.CompletedTask;
    }
}

public sealed class SmtpPasswordResetEmailSender(
    IOptions<PasswordResetOptions> passwordResetOptions,
    ILogger<SmtpPasswordResetEmailSender> logger) : IPasswordResetEmailSender
{
    private readonly PasswordResetOptions options = passwordResetOptions.Value;
    private readonly ILogger<SmtpPasswordResetEmailSender> logger = logger;

    public async Task SendAsync(
        PasswordResetEmail email,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(options.FromEmail))
        {
            throw new InvalidOperationException(
                "Password reset email delivery is enabled but the SMTP sender address is not configured.");
        }

        var rendered = BuildMessage(email);
        using var message = new MailMessage
        {
            From = new MailAddress(options.FromEmail, options.FromName),
            Subject = rendered.Subject,
            SubjectEncoding = Encoding.UTF8,
            Body = rendered.Text,
            BodyEncoding = Encoding.UTF8,
            IsBodyHtml = false
        };
        message.To.Add(new MailAddress(email.RecipientEmail));
        message.AlternateViews.Add(
            AlternateView.CreateAlternateViewFromString(
                rendered.Html,
                Encoding.UTF8,
                "text/html"));

        using var smtpClient = new SmtpClient(options.SmtpHost, options.SmtpPort)
        {
            EnableSsl = options.SmtpEnableSsl,
            DeliveryMethod = SmtpDeliveryMethod.Network,
            UseDefaultCredentials = false,
            Timeout = Math.Max(1, options.SendTimeoutSeconds) * 1_000
        };
        if (!string.IsNullOrWhiteSpace(options.SmtpUsername))
        {
            smtpClient.Credentials = new System.Net.NetworkCredential(
                options.SmtpUsername,
                options.SmtpPassword);
        }

        try
        {
            await smtpClient.SendMailAsync(message, cancellationToken);
        }
        catch (Exception exception) when (exception is SmtpException or InvalidOperationException)
        {
            logger.LogWarning(
                "Local SMTP rejected a password reset email. Host: {SmtpHost}, Port: {SmtpPort}",
                options.SmtpHost,
                options.SmtpPort);
            throw;
        }
    }

    private static RenderedEmail BuildMessage(PasswordResetEmail email)
    {
        var expiresAt = email.ExpiresAt.ToUniversalTime().ToString("O");
        return ClassPilotEmailTemplate.Render(new TransactionalEmailTemplate(
            "Reset your ClassPilot password",
            "A secure link is ready to reset your ClassPilot password.",
            "Reset your password",
            [
                "We received a request to reset your ClassPilot password.",
                $"This secure link expires at {expiresAt} UTC and can only be used once."
            ],
            "Reset your password",
            email.ResetUrl,
            "If you did not request this, you can safely ignore this email."));
    }
}

public sealed class ResendPasswordResetEmailSender(
    HttpClient httpClient,
    IOptions<PasswordResetOptions> passwordResetOptions,
    ILogger<ResendPasswordResetEmailSender> logger) : IPasswordResetEmailSender
{
    private readonly HttpClient httpClient = httpClient;
    private readonly PasswordResetOptions options = passwordResetOptions.Value;
    private readonly ILogger<ResendPasswordResetEmailSender> logger = logger;

    public async Task SendAsync(
        PasswordResetEmail email,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(options.ResendApiKey))
        {
            throw new InvalidOperationException(
                "Password reset email delivery is enabled but the Resend API key is not configured.");
        }

        using var request = new HttpRequestMessage(HttpMethod.Post, options.ResendApiUrl);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", options.ResendApiKey);
        request.Headers.TryAddWithoutValidation("Idempotency-Key", CreateIdempotencyKey(email.ResetUrl));
        var message = BuildMessage(email);
        request.Content = JsonContent.Create(new
        {
            from = FormatSender(),
            to = new[] { email.RecipientEmail },
            subject = message.Subject,
            text = message.Text,
            html = message.Html
        });

        using var timeoutSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutSource.CancelAfter(TimeSpan.FromSeconds(Math.Max(1, options.SendTimeoutSeconds)));

        using var response = await httpClient.SendAsync(request, timeoutSource.Token);
        if (response.IsSuccessStatusCode)
        {
            return;
        }

        logger.LogWarning(
            "Resend rejected a password reset email. StatusCode: {StatusCode}",
            (int)response.StatusCode);
        throw new InvalidOperationException(
            $"Resend rejected the password reset email with status {(int)response.StatusCode}.");
    }

    private string FormatSender() => string.IsNullOrWhiteSpace(options.FromName)
        ? options.FromEmail
        : $"{options.FromName} <{options.FromEmail}>";

    private static RenderedEmail BuildMessage(PasswordResetEmail email)
    {
        var expiresAt = email.ExpiresAt.ToUniversalTime().ToString("O");
        return ClassPilotEmailTemplate.Render(new TransactionalEmailTemplate(
            "Reset your ClassPilot password",
            "A secure link is ready to reset your ClassPilot password.",
            "Reset your password",
            [
                "We received a request to reset your ClassPilot password.",
                $"This secure link expires at {expiresAt} UTC and can only be used once."
            ],
            "Reset your password",
            email.ResetUrl,
            "If you did not request this, you can safely ignore this email."));
    }

    private static string CreateIdempotencyKey(string resetUrl)
    {
        var digest = SHA256.HashData(Encoding.UTF8.GetBytes(resetUrl));
        return $"classpilot-password-reset-{Convert.ToHexString(digest).ToLowerInvariant()}";
    }
}
