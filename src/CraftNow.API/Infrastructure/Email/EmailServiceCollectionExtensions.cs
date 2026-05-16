using Microsoft.Extensions.Logging;

namespace CraftNow.API.Infrastructure.Email;

public static class EmailServiceCollectionExtensions
{
    public static IServiceCollection AddEmailSender(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var provider = configuration["Email:Provider"] ?? "Console";

        // Log via a static logger factory rather than Console.WriteLine.
        using var loggerFactory = LoggerFactory.Create(b => b.AddConsole());
        var logger = loggerFactory.CreateLogger("EmailSetup");
        logger.LogInformation("Email provider resolved to: {Provider}", provider);

        switch (provider)
        {
            case "Smtp":
                var opts = new SmtpEmailSenderOptions
                {
                    FromAddress = configuration["Email:FromAddress"],
                    FromName = configuration["Email:FromName"]
                };
                configuration.GetSection("Email:Smtp").Bind(opts);
                services.AddSingleton(opts);
                services.AddSingleton<IEmailSender, SmtpEmailSender>();
                break;

            case "Console":
            default:
                services.AddSingleton<IEmailSender, ConsoleEmailSender>();
                break;
        }

        return services;
    }
}
