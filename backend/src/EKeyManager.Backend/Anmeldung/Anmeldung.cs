using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;

namespace EKeyManager.Backend.Anmeldung;

/// <summary>Prüft Access-Token von Authentik und die beiden Rollen, siehe docs/sicherheitskonzept.md.</summary>
public static class Anmeldung
{
    public static void AddAnmeldung(this WebApplicationBuilder builder)
    {
        builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
        builder.Services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<IConfiguration>((jwt, konfiguration) =>
            {
                jwt.Authority = konfiguration["Authentik:Issuer"];
                jwt.MapInboundClaims = false;
                var pruefung = jwt.TokenValidationParameters;
                pruefung.ValidIssuer = konfiguration["Authentik:Issuer"];
                pruefung.ValidAudience = konfiguration["Authentik:Audience"];
                pruefung.NameClaimType = "name";
                pruefung.RoleClaimType = "groups";
                // Der Standard von fünf Minuten verlängerte jedes Token um die Hälfte seiner Laufzeit.
                pruefung.ClockSkew = TimeSpan.FromSeconds(30);
            })
            .Validate(
                jwt => !string.IsNullOrWhiteSpace(jwt.TokenValidationParameters.ValidIssuer)
                    && !string.IsNullOrWhiteSpace(jwt.TokenValidationParameters.ValidAudience),
                "Authentik__Issuer und Authentik__Audience müssen gesetzt sein.")
            .ValidateOnStart();

        // Beide gleich, damit ein vergessener Rechte-Eintrag sperrt statt öffnet.
        var eineDerGruppen = new AuthorizationPolicyBuilder().RequireRole(Rollen.Ausgabe, Rollen.Admin).Build();
        builder.Services.AddAuthorizationBuilder()
            .SetDefaultPolicy(eineDerGruppen)
            .SetFallbackPolicy(eineDerGruppen)
            .AddPolicy(Rollen.NurAdmin, richtlinie => richtlinie.RequireRole(Rollen.Admin));
    }

    /// <summary>Nach <c>UseGrundgeruest</c>, damit auch 401 und 403 Problem Details liefern.</summary>
    public static void UseAnmeldung(this WebApplication app)
    {
        app.UseAuthentication();
        app.UseAuthorization();
    }

    /// <summary>Für die Oberfläche, die Aktionen ohne Berechtigung ausblendet.</summary>
    public static void MapIch(this IEndpointRouteBuilder api) =>
        api.MapGet("/ich", (ClaimsPrincipal benutzer) =>
            new Ich(benutzer.Identity?.Name, benutzer.IsInRole(Rollen.Admin)));

    public sealed record Ich(string? Name, bool Admin);
}
