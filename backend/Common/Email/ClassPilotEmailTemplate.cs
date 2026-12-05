using System.Net;
using System.Text;

namespace ClassPilot.Api.Common.Email;

public sealed record TransactionalEmailTemplate(
    string Subject,
    string PreviewText,
    string Heading,
    IReadOnlyList<string> Paragraphs,
    string? ActionLabel,
    string? ActionUrl,
    string FooterText);

public sealed record RenderedEmail(
    string Subject,
    string Text,
    string Html);

/// <summary>
/// Renders the shared ClassPilot transactional email shell for every provider.
/// Content is encoded here so feature senders cannot accidentally inject markup.
/// </summary>
public static class ClassPilotEmailTemplate
{
    public static RenderedEmail Render(TransactionalEmailTemplate template)
    {
        ArgumentNullException.ThrowIfNull(template);

        var html = new StringBuilder();
        html.Append("<!doctype html><html lang=\"en\"><head><meta charset=\"utf-8\">");
        html.Append("<meta name=\"viewport\" content=\"width=device-width, initial-scale=1\">");
        html.Append("<title>").Append(Html(template.Subject)).Append("</title></head>");
        html.Append("<body style=\"margin:0;background:#f8fafc;color:#0f172a;font-family:Arial,Helvetica,sans-serif;\">");
        html.Append("<div style=\"display:none;max-height:0;overflow:hidden;opacity:0;\">")
            .Append(Html(template.PreviewText))
            .Append("</div>");
        html.Append("<table role=\"presentation\" width=\"100%\" cellpadding=\"0\" cellspacing=\"0\" border=\"0\">");
        html.Append("<tr><td align=\"center\" style=\"padding:40px 16px;\">");
        html.Append("<table role=\"presentation\" width=\"100%\" cellpadding=\"0\" cellspacing=\"0\" border=\"0\" style=\"max-width:600px;background:#ffffff;border:1px solid #e2e8f0;border-radius:16px;\">");
        html.Append("<tr><td style=\"padding:28px 32px;background:#201d50;border-radius:16px 16px 0 0;\">");
        html.Append("<p style=\"margin:0;color:#ffffff;font-size:20px;font-weight:700;letter-spacing:-0.02em;\">ClassPilot</p>");
        html.Append("</td></tr><tr><td style=\"padding:36px 32px 24px;\">");
        html.Append("<h1 style=\"margin:0 0 20px;color:#0f172a;font-size:28px;line-height:1.2;\">")
            .Append(Html(template.Heading))
            .Append("</h1>");

        foreach (var paragraph in template.Paragraphs)
        {
            html.Append("<p style=\"margin:0 0 16px;color:#334155;font-size:16px;line-height:1.6;\">")
                .Append(Html(paragraph))
                .Append("</p>");
        }

        if (!string.IsNullOrWhiteSpace(template.ActionLabel)
            && !string.IsNullOrWhiteSpace(template.ActionUrl))
        {
            html.Append("<p style=\"margin:28px 0;\"><a href=\"")
                .Append(Html(template.ActionUrl))
                .Append("\" style=\"display:inline-block;padding:13px 22px;background:#4f46e5;color:#ffffff;text-decoration:none;border-radius:8px;font-size:15px;font-weight:700;\">")
                .Append(Html(template.ActionLabel))
                .Append("</a></p>");
        }

        html.Append("<p style=\"margin:0;color:#64748b;font-size:14px;line-height:1.6;\">")
            .Append(Html(template.FooterText))
            .Append("</p></td></tr>");
        html.Append("<tr><td style=\"padding:20px 32px;border-top:1px solid #e2e8f0;\">");
        html.Append("<p style=\"margin:0;color:#94a3b8;font-size:12px;line-height:1.5;\">You are receiving this security email from ClassPilot.</p>");
        html.Append("</td></tr></table></td></tr></table></body></html>");

        var text = new StringBuilder()
            .AppendLine("ClassPilot")
            .AppendLine()
            .AppendLine(template.Heading)
            .AppendLine();
        foreach (var paragraph in template.Paragraphs)
        {
            text.AppendLine(paragraph).AppendLine();
        }

        if (!string.IsNullOrWhiteSpace(template.ActionLabel)
            && !string.IsNullOrWhiteSpace(template.ActionUrl))
        {
            text.Append(template.ActionLabel).Append(": ").AppendLine(template.ActionUrl).AppendLine();
        }

        text.AppendLine(template.FooterText)
            .AppendLine()
            .Append("You are receiving this security email from ClassPilot.");

        return new RenderedEmail(template.Subject, text.ToString(), html.ToString());
    }

    private static string Html(string value) => WebUtility.HtmlEncode(value);
}
