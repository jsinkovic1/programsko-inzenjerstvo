using CharterBackend.IntegrationTests.Baza;
using Microsoft.AspNetCore.Mvc.Testing;
using Npgsql;

namespace CharterBackend.IntegrationTests.Api;

// Pokreće cijeli backend u memoriji testa (bez otvaranja porta) nad pravim PostgreSQL-om iz kontejnera.
// Program.cs čita bazu, Google i JWT postavke iz varijabli okruženja, pa ih factory postavlja
// prije prvog pokretanja aplikacije. Sve vrijednosti su samo testne.
public sealed class CharterApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const string TestniJwtKljuc = "testni-jwt-kljuc-samo-za-api-testove-0123456789";
    public const string TestniGoogleClientId = "testni-client-id.apps.googleusercontent.com";

    public PostgresBaza Baza { get; } = new();

    public async ValueTask InitializeAsync()
    {
        await Baza.InitializeAsync();

        var veza = new NpgsqlConnectionStringBuilder(Baza.ConnectionString);
        Environment.SetEnvironmentVariable("HOST_ADDRESS", veza.Host);
        Environment.SetEnvironmentVariable("HOST_PORT", veza.Port.ToString());
        Environment.SetEnvironmentVariable("DATABASE_NAME", veza.Database);
        Environment.SetEnvironmentVariable("DATABASE_USER", veza.Username);
        Environment.SetEnvironmentVariable("DATABASE_PASSWORD", veza.Password);
        Environment.SetEnvironmentVariable("GOOGLE_CLIENT_ID", TestniGoogleClientId);
        Environment.SetEnvironmentVariable("GOOGLE_CLIENT_SECRET", "testni-client-secret");
        Environment.SetEnvironmentVariable("Jwt__Secret", TestniJwtKljuc);
    }

    // Klijent bez automatskog praćenja preusmjeravanja i bez spremanja kolačića:
    // testovi sami šalju kolačić ACCESS_TOKEN i sami provjeravaju 302.
    // HTTPS adresa, jer Program.cs ima UseHttpsRedirection.
    public HttpClient NoviKlijent() => CreateClient(new WebApplicationFactoryClientOptions
    {
        BaseAddress = new Uri("https://localhost"),
        AllowAutoRedirect = false,
        HandleCookies = false
    });

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        await Baza.DisposeAsync();
    }
}

// Svi API testovi dijele jednu aplikaciju i jedan kontejner te se izvode jedan za drugim
[CollectionDefinition(Naziv)]
public class ApiKolekcija : ICollectionFixture<CharterApiFactory>
{
    public const string Naziv = "API";
}
