using Microsoft.OpenApi.Models;

namespace CraftNow.API.Infrastructure.Startup;

/// <summary>
/// SwaggerGen with a Bearer-JWT security definition so the "Authorize" button in
/// the UI prompts for a token and applies it globally (every authenticated action
/// gets the lock icon without per-action <c>[SwaggerSecurity]</c> attributes).
/// </summary>
public static class CraftNowSwaggerExtensions
{
    public static IServiceCollection AddCraftNowSwagger(this IServiceCollection services)
    {
        services.AddEndpointsApiExplorer();
        services.AddSwaggerGen(c =>
        {
            var bearer = new OpenApiSecurityScheme
            {
                Name = "Authorization",
                Type = SecuritySchemeType.Http,
                Scheme = "bearer",
                BearerFormat = "JWT",
                In = ParameterLocation.Header,
                Description = "Paste a JWT from /auth/login (no 'Bearer ' prefix — Swagger adds it).",
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            };
            c.AddSecurityDefinition("Bearer", bearer);
            c.AddSecurityRequirement(new OpenApiSecurityRequirement
            {
                [bearer] = Array.Empty<string>()
            });
        });

        return services;
    }
}
