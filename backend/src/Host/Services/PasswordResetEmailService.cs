using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.AspNetCore.WebUtilities;
using MimeKit;

namespace Backend.Services;

public sealed class PasswordResetEmailService(IConfiguration configuration, IWebHostEnvironment environment)
{
    public async Task SendAsync(string email, string token, CancellationToken cancellationToken)
    {
        var frontendUrl = configuration["PasswordReset:FrontendUrl"]
            ?? throw new InvalidOperationException("Configure PasswordReset:FrontendUrl.");
        var resetLink = QueryHelpers.AddQueryString(
            $"{frontendUrl.TrimEnd('/')}/reset-password",
            new Dictionary<string, string?> { ["email"] = email, ["token"] = token });

        var host = configuration["Smtp:Host"]
            ?? throw new InvalidOperationException("Configure Smtp:Host.");
        var sender = configuration["Smtp:Email"]
            ?? throw new InvalidOperationException("Configure Smtp:Email.");
        var password = configuration["Smtp:Password"]
            ?? throw new InvalidOperationException("Configure Smtp:Password.");

        var message = new MimeMessage();
        message.From.Add(MailboxAddress.Parse(sender));
        message.To.Add(MailboxAddress.Parse(email));
        message.Subject = "Восстановление пароля";
        message.Body = new TextPart("plain")
        {
            Text = $"Для смены пароля перейдите по ссылке:\n{resetLink}"
        };

        using var client = new SmtpClient();
        if (environment.IsDevelopment())
            client.CheckCertificateRevocation = configuration.GetValue("Smtp:CheckCertificateRevocation", true);
        var port = configuration.GetValue("Smtp:Port", 465);
        var security = port == 465 ? SecureSocketOptions.SslOnConnect : SecureSocketOptions.StartTls;
        await client.ConnectAsync(host, port, security, cancellationToken);
        await client.AuthenticateAsync(sender, password, cancellationToken);
        await client.SendAsync(FormatOptions.Default, new SmtpSendRequest(message), cancellationToken);
        await client.DisconnectAsync(true, cancellationToken);
    }
}
