namespace CraftNow.API.Infrastructure.Email;

/// <summary>
/// SMTP implementation of <see cref="IEmailSender"/>. Stub.
///
/// Activate with config:
///   Email__Provider=Smtp
///   Email__FromAddress=no-reply@craftnow.ge
///   Email__FromName=CraftNow
///   Email__Smtp__Host=smtp-relay.brevo.com   (or Azure Communication Services, SendGrid, etc.)
///   Email__Smtp__Port=587
///   Email__Smtp__Username=...
///   Email__Smtp__Password=...
///   Email__Smtp__UseStartTls=true
///
/// To finish the implementation:
///   1. Add NuGet:  dotnet add package MailKit
///   2. Connect with <c>SmtpClient</c>, <c>ConnectAsync</c>, <c>AuthenticateAsync</c>, <c>SendAsync</c>.
///   3. Build the <c>MimeMessage</c> from <see cref="EmailMessage"/>.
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

    public Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default)
    {
        // TODO(smtp): wire MailKit here; until then, no-op so the flow still works in dev.
        _logger.LogWarning(
            "SmtpEmailSender is a stub; install MailKit and finish the implementation. " +
            "Would send to {To} subject={Subject}.",
            message.ToAddress, message.Subject);
        return Task.CompletedTask;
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
