using CraftNow.API.Infrastructure.Geocoding;
using CraftNow.API.Services;

namespace CraftNow.API.Infrastructure.Startup;

/// <summary>
/// Business-logic services. Everything here is <c>Scoped</c>; they share the
/// request-scoped <c>ApplicationDbContext</c> and are disposed after the response.
/// Pluggable infrastructure (file storage, email, payments) is registered via
/// its own extension — those selectors live next to their implementations.
/// </summary>
public static class CraftNowServicesExtensions
{
    public static IServiceCollection AddCraftNowServices(this IServiceCollection services)
    {
        services.AddScoped<IRefreshTokenService, RefreshTokenService>();
        services.AddScoped<IAuditLogger, AuditLogger>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<ICraftsmanService, CraftsmanService>();
        services.AddScoped<IBookingService, BookingService>();
        services.AddScoped<IJobRequestService, JobRequestService>();
        services.AddScoped<IReviewService, ReviewService>();
        services.AddScoped<IFavoriteService, FavoriteService>();
        services.AddScoped<IMessageService, MessageService>();
        services.AddScoped<INotificationService, NotificationService>();
        services.AddScoped<IPaymentsService, PaymentsService>();
        services.AddScoped<IAvailabilityService, AvailabilityService>();
        services.AddScoped<IQuoteService, QuoteService>();
        services.AddScoped<IInvoiceService, InvoiceService>();
        services.AddScoped<IReferralService, ReferralService>();
        services.AddScoped<IAdminService, AdminService>();
        services.AddScoped<ICreditService, CreditService>();
        services.AddMemoryCache();

        // Geocoding (Nominatim / OpenStreetMap). Policy requires a real User-Agent
        // with contact email so their maintainers can reach us if we ever abuse the
        // public endpoint. Registered as transient on a named HttpClient so the
        // factory handles socket reuse.
        services.AddHttpClient<IGeocoder, NominatimGeocoder>(client =>
        {
            client.BaseAddress = new Uri("https://nominatim.openstreetmap.org/");
            client.DefaultRequestHeaders.UserAgent.ParseAdd("CraftNow/1.0 (+mailto:craftnow.api@gmail.com)");
            client.Timeout = TimeSpan.FromSeconds(5);
        });

        return services;
    }
}
