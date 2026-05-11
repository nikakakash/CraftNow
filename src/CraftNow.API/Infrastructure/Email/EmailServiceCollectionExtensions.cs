namespace CraftNow.API.Infrastructure.Email;

public static class EmailServiceCollectionExtensions
{
    public static IServiceCollection AddEmailSender(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var provider = configuration["Email:Provider"] ?? "Console";

        Console.WriteLine($"[EMAIL-SETUP] Email provider resolved to: {provider}");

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
