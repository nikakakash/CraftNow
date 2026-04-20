namespace CraftNow.API.Infrastructure.Email;

/// <summary>
/// Default <see cref="IEmailSender"/> used in dev / when no SMTP is configured.
/// Logs the whole message via <see cref="ILogger"/> so email flows are end-to-end testable without a provider.
/// </summary>
public sealed class ConsoleEmailSender : IEmailSender
{
    private readonly ILogger<ConsoleEmailSender> _logger;

    public ConsoleEmailSender(ILogger<ConsoleEmailSender> logger) => _logger = logger;

    public Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation(
            "[EMAIL-STUB] template={Template} to={To} subject={Subject}\n--- HTML ---\n{Html}\n--- TEXT ---\n{Text}",
            message.Template ?? "(none)",
            message.ToAddress,
            message.Subject,
            message.HtmlBody,
            message.TextBody ?? "(none)");

        return Task.CompletedTask;
    }
}
