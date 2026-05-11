using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;

namespace CraftNow.API.Infrastructure.Email;

/// <summary>
/// SMTP implementation of <see cref="IEmailSender"/> using MailKit + Brevo relay.
///
/// Activate with config (user-secrets or env vars):
///   Email__Provider=Smtp
///   Email__FromAddress=craftnow.api@gmail.com
///   Email__FromName=CraftNow
///   Email__Smtp__Host=smtp-relay.brevo.com
///   Email__Smtp__Port=587
///   Email__Smtp__Username=craftnow.api@gmail.com
///   Email__Smtp__Password=xsmtpsib-...
///   Email__Smtp__UseStartTls=true
/// </summary>
public sealed class SmtpEmailSender : IEmailSender
{
    private readonly SmtpEmailSenderOptions _options;
    private readonly ILogger<SmtpEmailSender> _logger;

    public SmtpEmailSender(SmtpEmailSenderOptions options, ILogger<SmtpEmailSender> logger)
    {
        _options = options;
        _logger = logger;

        if (string.IsNullOrWhiteSpace(_options.Host))
            throw new InvalidOperationException("Email__Smtp__Host is required when Email__Provider=Smtp.");
        if (string.IsNullOrWhiteSpace(_options.FromAddress))
            throw new InvalidOperationException("Email__FromAddress is required when Email__Provider=Smtp.");
    }

    public async Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default)
    {
        var mime = new MimeMessage();
        mime.From.Add(new MailboxAddress(_options.FromName ?? "CraftNow", _options.FromAddress));
        mime.To.Add(new MailboxAddress(message.ToName, message.ToAddress));
        mime.Subject = message.Subject;

        var builder = new BodyBuilder();
        if (!string.IsNullOrWhiteSpace(message.HtmlBody))
            builder.HtmlBody = message.HtmlBody;
        if (!string.IsNullOrWhiteSpace(message.TextBody))
            builder.TextBody = message.TextBody;
        mime.Body = builder.ToMessageBody();

        using var client = new SmtpClient();
        try
        {
            var socketOptions = _options.UseStartTls
                ? SecureSocketOptions.StartTls
                : SecureSocketOptions.Auto;

            await client.ConnectAsync(_options.Host, _options.Port, socketOptions, cancellationToken);

            if (!string.IsNullOrWhiteSpace(_options.Username))
                await client.AuthenticateAsync(_options.Username, _options.Password, cancellationToken);

            await client.SendAsync(mime, cancellationToken);

            _logger.LogInformation(
                "Email sent to {To} subject={Subject} template={Template}",
                message.ToAddress, message.Subject, message.Template ?? "(none)");
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Failed to send email to {To} subject={Subject} via {Host}:{Port}",
                message.ToAddress, message.Subject, _options.Host, _options.Port);
            throw;
        }
        finally
        {
            if (client.IsConnected)
                await client.DisconnectAsync(true, cancellationToken);
        }
    }
}

public sealed class SmtpEmailSenderOptions
{
    public string? Host { get; set; }
    public int Port { get; set; } = 587;
    public string? Username { get; set; }
    public string? Password { get; set; }
    public bool UseStartTls { get; set; } = true;
    public string? FromAddress { get; set; }
    public string? FromName { get; set; }
}
