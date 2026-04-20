namespace CraftNow.API.Infrastructure.Email;

/// <summary>
/// Transactional email abstraction.
/// Default implementation is <see cref="ConsoleEmailSender"/> which logs emails instead of sending.
/// When you have an SMTP provider, switch <c>Email:Provider=Smtp</c> and finish <see cref="SmtpEmailSender"/>.
/// </summary>
public interface IEmailSender
{
    Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default);
}

public sealed class EmailMessage
{
    public required string ToAddress { get; init; }
    public string? ToName { get; init; }
    public required string Subject { get; init; }
    public required string HtmlBody { get; init; }
    public string? TextBody { get; init; }
    /// <summary>Logical template name — used for logging/metrics. Optional.</summary>
    public string? Template { get; init; }
}
