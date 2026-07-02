namespace CraftNow.API.Infrastructure.Payments;

public static class PaymentsServiceCollectionExtensions
{
    /// <summary>
    /// Binds <see cref="IPaymentGateway"/> based on <c>Payments:Provider</c> config:
    /// "NoOp" (default), "Flitt", "BogIPay", or "TbcPay". Credentials for the selected provider are bound from config.
    /// </summary>
    public static IServiceCollection AddPaymentGateway(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var provider = configuration["Payments:Provider"] ?? "NoOp";

        switch (provider)
        {
            case "Flitt":
                var flittOpts = new FlittOptions();
                configuration.GetSection("Payments:Flitt").Bind(flittOpts);
                services.AddSingleton(flittOpts);
                services.AddHttpClient<IPaymentGateway, FlittGateway>(client =>
                {
                    client.Timeout = TimeSpan.FromSeconds(30);
                });
                break;

            case "BogIPay":
                var bogOpts = new BogIPayOptions();
                configuration.GetSection("Payments:BogIPay").Bind(bogOpts);
                services.AddSingleton(bogOpts);
                services.AddHttpClient<IPaymentGateway, BogIPayGateway>(client =>
                {
                    client.Timeout = TimeSpan.FromSeconds(30);
                });
                break;

            case "TbcPay":
                var tbcOpts = new TbcPayOptions();
                configuration.GetSection("Payments:TbcPay").Bind(tbcOpts);
                services.AddSingleton(tbcOpts);
                services.AddSingleton<IPaymentGateway, TbcPayGateway>();
                break;

            case "NoOp":
            default:
                services.AddSingleton<IPaymentGateway, NoOpPaymentGateway>();
                break;
        }

        return services;
    }
}
