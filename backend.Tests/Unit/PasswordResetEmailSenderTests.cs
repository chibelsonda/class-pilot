using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using ClassPilot.Api.Features.Auth.Services;
using ClassPilot.Api.Settings;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace ClassPilot.Api.Tests.Unit;

public sealed class PasswordResetEmailSenderTests
{
    [Fact]
    public async Task Resend_sender_posts_a_reset_email_without_leaking_the_raw_token_in_idempotency_headers()
    {
        var handler = new CapturingHandler(HttpStatusCode.OK);
        using var httpClient = new HttpClient(handler);
        var sender = CreateSender(httpClient);
        const string rawToken = "synthetic-reset-token";

        await sender.SendAsync(
            new PasswordResetEmail(
                "teacher@example.test",
                $"https://class.cyfrintech.com/reset-password?token={rawToken}",
                DateTime.UtcNow.AddMinutes(60)),
            CancellationToken.None);

        Assert.NotNull(handler.Request);
        Assert.Equal(HttpMethod.Post, handler.Request!.Method);
        Assert.Equal("https://api.resend.com/emails", handler.Request.RequestUri?.ToString());
        Assert.Equal("Bearer", handler.Request.Headers.Authorization?.Scheme);
        Assert.Equal("re_test_key", handler.Request.Headers.Authorization?.Parameter);
        Assert.DoesNotContain(
            rawToken,
            handler.Request.Headers.GetValues("Idempotency-Key").Single(),
            StringComparison.Ordinal);

        using var body = JsonDocument.Parse(handler.RequestBody!);
        Assert.Equal("teacher@example.test", body.RootElement.GetProperty("to")[0].GetString());
        Assert.Contains(rawToken, body.RootElement.GetProperty("text").GetString(), StringComparison.Ordinal);
        Assert.Contains("background:#201d50", body.RootElement.GetProperty("html").GetString(), StringComparison.Ordinal);
        Assert.Contains("Reset your password", body.RootElement.GetProperty("html").GetString(), StringComparison.Ordinal);
        Assert.Contains("ClassPilot", body.RootElement.GetProperty("from").GetString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Resend_sender_escapes_dynamic_template_content_in_html()
    {
        var handler = new CapturingHandler(HttpStatusCode.OK);
        using var httpClient = new HttpClient(handler);
        var sender = CreateSender(httpClient);

        await sender.SendAsync(
            new PasswordResetEmail(
                "teacher@example.test",
                "https://class.cyfrintech.com/reset-password?token=synthetic\"&next=<unsafe>",
                DateTime.UtcNow.AddMinutes(60)),
            CancellationToken.None);

        using var body = JsonDocument.Parse(handler.RequestBody!);
        var html = body.RootElement.GetProperty("html").GetString();
        Assert.NotNull(html);
        Assert.Contains("&quot;", html, StringComparison.Ordinal);
        Assert.Contains("&lt;unsafe&gt;", html, StringComparison.Ordinal);
        Assert.DoesNotContain("<unsafe>", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Resend_sender_throws_when_the_provider_rejects_the_message()
    {
        var handler = new CapturingHandler(HttpStatusCode.Unauthorized);
        using var httpClient = new HttpClient(handler);
        var sender = CreateSender(httpClient);

        await Assert.ThrowsAsync<InvalidOperationException>(() => sender.SendAsync(
            new PasswordResetEmail(
                "teacher@example.test",
                "https://class.cyfrintech.com/reset-password?token=synthetic",
                DateTime.UtcNow.AddMinutes(60)),
            CancellationToken.None));
    }

    private static ResendPasswordResetEmailSender CreateSender(HttpClient httpClient) =>
        new(
            httpClient,
            Options.Create(new PasswordResetOptions
            {
                Provider = "Resend",
                ResendApiKey = "re_test_key",
                ResendApiUrl = "https://api.resend.com/emails",
                FromEmail = "no-reply@cyfrintech.com",
                FromName = "ClassPilot",
                SendTimeoutSeconds = 10
            }),
            NullLogger<ResendPasswordResetEmailSender>.Instance);

    private sealed class CapturingHandler(HttpStatusCode statusCode) : HttpMessageHandler
    {
        public HttpRequestMessage? Request { get; private set; }

        public string? RequestBody { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            Request = request;
            RequestBody = await request.Content!.ReadAsStringAsync(cancellationToken);
            return new HttpResponseMessage(statusCode);
        }
    }
}
