using System.Net.Http.Headers;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;

namespace EKeyManager.Backend.Tests;

/// <summary>Ersetzt den Abruf der Authentik-Schlüssel. Geprüft werden die Token wie im Betrieb.</summary>
public static class Testanmeldung
{
    public const string Issuer = "https://auth.fsrfb4.de/application/o/ekey-manager/";
    public const string Audience = "ekey-manager";
    public const string Ausgabe = "ekey-ausgabe", Admin = "ekey-admin";

    private static readonly SecurityKey Schluessel = NeuerSchluessel();

    public static SecurityKey NeuerSchluessel() =>
        new RsaSecurityKey(RSA.Create(2048)) { KeyId = Guid.NewGuid().ToString() };

    public static void Einrichten(IServiceCollection dienste) =>
        dienste.Configure<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme, optionen =>
        {
            optionen.Configuration = new OpenIdConnectConfiguration { Issuer = Issuer };
            optionen.Configuration.SigningKeys.Add(Schluessel);
        });

    public static string Token(
        string[] gruppen, string issuer = Issuer, string audience = Audience,
        int gueltigeMinuten = 10, SecurityKey? schluessel = null) =>
        new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = issuer,
            Audience = audience,
            NotBefore = DateTime.UtcNow.AddHours(-1),
            Expires = DateTime.UtcNow.AddMinutes(gueltigeMinuten),
            Claims = new Dictionary<string, object>
            {
                ["sub"] = "testkennung",
                ["name"] = "Test Mitglied",
                ["groups"] = gruppen,
            },
            SigningCredentials = new SigningCredentials(schluessel ?? Schluessel, SecurityAlgorithms.RsaSha256),
        });

    public static HttpClient Als(this HttpClient client, params string[] gruppen) => client.MitToken(Token(gruppen));

    public static HttpClient MitToken(this HttpClient client, string token)
    {
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }
}
