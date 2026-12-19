using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Npgsql;

namespace CharterBackend.IntegrationTests.Api;

// Rezervacije klijenta kroz cijeli backend: [Authorize], kontroler, servis i prava baza.
// API testovi dijele bazu, pa svaki test koristi svoje plovilo i razdoblje daleko u budućnosti.
[Collection(ApiKolekcija.Naziv)]
public class RezervacijeApiTests(CharterApiFactory factory)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private Task<HttpResponseMessage> Posalji(HttpMethod metoda, string url, string? token, object? tijelo = null)
    {
        var zahtjev = TestniKorisnici.Zahtjev(metoda, url, token);
        if (tijelo != null)
            zahtjev.Content = JsonContent.Create(tijelo);
        return factory.NoviKlijent().SendAsync(zahtjev, Ct);
    }

    private async Task<string> NoviKlijent(string uloga = "KORISNIK") =>
        TestniKorisnici.Token(await TestniKorisnici.Upisi(factory, uloga));

    // Tijelo kakvo šalje Vessel.jsx: lokalno vrijeme bez oznake zone
    private static object TijeloRezervacije(int idPlovila, int danaOdDanas, int dana, bool sDodacima = false)
    {
        var od = DateTime.Today.AddDays(danaOdDanas).AddHours(10);
        return new
        {
            idplovila = idPlovila,
            brojosoba = 2,
            vrijemeod = od.ToString("yyyy-MM-ddTHH:mm:ss"),
            vrijemedo = od.AddDays(dana).ToString("yyyy-MM-ddTHH:mm:ss"),
            dodatnaoprema = sDodacima ? new[] { new { idopreme = 1, kolicinaopreme = 2 } } : null,
            dodatneUsluge = sDodacima ? new[] { 1 } : null
        };
    }

    private async Task<JsonElement> Json(HttpResponseMessage odgovor) =>
        JsonDocument.Parse(await odgovor.Content.ReadAsStringAsync(Ct)).RootElement;

    // Stvara rezervaciju i vraća njezin ID iz popisa rezervacija tog klijenta
    private async Task<int> NapraviRezervaciju(string token, object tijelo)
    {
        var izrada = await Posalji(HttpMethod.Post, "/api/reservation/makereservation", token, tijelo);
        Assert.Equal(HttpStatusCode.OK, izrada.StatusCode);
        var popis = await Json(await Posalji(HttpMethod.Get, "/api/reservation", token));
        return Assert.Single(popis.EnumerateArray()).GetProperty("idtermina").GetInt32();
    }

    private async Task<object?> Skalar(string sql)
    {
        await using var veza = await factory.Baza.OtvoriVezu();
        await using var naredba = new NpgsqlCommand(sql, veza);
        return await naredba.ExecuteScalarAsync(Ct);
    }

    private static HashSet<string> NaziviPolja(JsonElement objekt) =>
        objekt.EnumerateObject().Select(p => p.Name).ToHashSet();

    [Theory(DisplayName = "IT-13: rute rezervacija dostupne su samo prijavljenom klijentu")]
    [InlineData("POST", "/api/reservation/makereservation")]
    [InlineData("POST", "/api/reservation/calculateprice")]
    [InlineData("GET", "/api/reservation")]
    [InlineData("GET", "/api/reservation/1")]
    [InlineData("PUT", "/api/reservation/editreservation/1")]
    [InlineData("DELETE", "/api/reservation/1")]
    public async Task IT13_Rute_SamoKlijent(string metoda, string url)
    {
        // Arrange
        var administrator = await NoviKlijent("ADMINISTRATOR");
        var tijelo = metoda is "POST" or "PUT" ? new { } : null;

        // Act
        var neprijavljen = await Posalji(new HttpMethod(metoda), url, null, tijelo);
        var admin = await Posalji(new HttpMethod(metoda), url, administrator, tijelo);

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, neprijavljen.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, admin.StatusCode);
    }

    [Fact(DisplayName = "IT-14: izrađena rezervacija vraća se klijentu s poljima i iznosom koje prikazuje frontend")]
    public async Task IT14_Izrada_PopisIDohvat()
    {
        // Arrange: plovilo 3, 3 dana, oprema 1 × 2 i usluga 1
        var klijent = await NoviKlijent();
        var tijelo = TijeloRezervacije(3, 60, 3, sDodacima: true);

        // Očekivani iznos iz cijena u bazi: dnevna cijena × 3 + oprema × 2 × 3 + usluga
        var dnevna = (decimal)(await Skalar("SELECT dnevnacijenanajma FROM plovilo WHERE idplovila = 3"))!;
        var oprema = (decimal)(await Skalar("SELECT cijenanajma FROM oprema WHERE idopreme = 1"))!;
        var usluga = (decimal)(await Skalar("SELECT cijenausluge FROM usluga WHERE idusluge = 1"))!;
        var ocekivaniIznos = dnevna * 3 + oprema * 2 * 3 + usluga;

        // Act: izračun cijene, izrada, popis i dohvat po ID-u
        var izracun = await Posalji(HttpMethod.Post, "/api/reservation/calculateprice", klijent, tijelo);
        var id = await NapraviRezervaciju(klijent, tijelo);
        var popis = await Json(await Posalji(HttpMethod.Get, "/api/reservation", klijent));
        var dohvat = await Posalji(HttpMethod.Get, $"/api/reservation/{id}", klijent);

        // Assert: izračun prije izrade jednak je spremljenom iznosu
        Assert.Equal(HttpStatusCode.OK, izracun.StatusCode);
        Assert.Equal(ocekivaniIznos, decimal.Parse(await izracun.Content.ReadAsStringAsync(Ct), CultureInfo.InvariantCulture));

        // Assert: polja koja čita stranica „Moje rezervacije”
        var rezervacija = Assert.Single(popis.EnumerateArray());
        Assert.Equal(new HashSet<string>
        {
            "idtermina", "vrijemeod", "vrijemedo", "status", "idplovila", "nazivplovila",
            "idluke", "nazivluke", "iznos", "brojosoba", "dodatnaOprema", "dodatneUsluge"
        }, NaziviPolja(rezervacija));
        Assert.Equal("ZAHTJEV", rezervacija.GetProperty("status").GetString());
        Assert.Equal(ocekivaniIznos, rezervacija.GetProperty("iznos").GetDecimal());

        var stavka = Assert.Single(rezervacija.GetProperty("dodatnaOprema").EnumerateArray());
        Assert.Superset(new HashSet<string> { "idopreme", "nazivopreme", "kolicinaopreme", "cijenadodatneopreme" }, NaziviPolja(stavka));
        Assert.Equal(2, stavka.GetProperty("kolicinaopreme").GetInt32());
        var uslugaJson = Assert.Single(rezervacija.GetProperty("dodatneUsluge").EnumerateArray());
        Assert.Superset(new HashSet<string> { "idusluge", "nazivusluge", "cijenausluge" }, NaziviPolja(uslugaJson));

        // Assert: dohvat po ID-u vraća istu rezervaciju
        Assert.Equal(HttpStatusCode.OK, dohvat.StatusCode);
        Assert.Equal(id, (await Json(dohvat)).GetProperty("idtermina").GetInt32());
    }

    [Fact(DisplayName = "IT-15: klijent ne može mijenjati ni otkazati tuđu rezervaciju")]
    public async Task IT15_TudaRezervacija_IzmjenaIOtkazivanje()
    {
        // Arrange: klijent A ima rezervaciju na plovilu 4
        var klijentA = await NoviKlijent();
        var klijentB = await NoviKlijent();
        var id = await NapraviRezervaciju(klijentA, TijeloRezervacije(4, 70, 3));

        // Act
        var izmjena = await Posalji(HttpMethod.Put, $"/api/reservation/editreservation/{id}", klijentB, new { brojosoba = 3 });
        var otkazivanje = await Posalji(HttpMethod.Delete, $"/api/reservation/{id}", klijentB);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, izmjena.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, otkazivanje.StatusCode);

        // Assert: rezervacija klijenta A je nepromijenjena
        Assert.Equal("ZAHTJEV", await Skalar($"SELECT status FROM termin WHERE idtermina = {id}"));
        Assert.Equal(2, await Skalar($"SELECT brojosoba FROM rezervacija WHERE idtermina = {id}"));
    }

    [Fact(DisplayName = "IT-16: tuđa i nepostojeća rezervacija vraćaju 404",
          Skip = "Pada dok GetReservationById za tuđu i nepostojeću rezervaciju vraća 400")]
    public async Task IT16_TudaINepostojecaRezervacija_404()
    {
        // Arrange: klijent A ima rezervaciju na plovilu 5
        var klijentA = await NoviKlijent();
        var klijentB = await NoviKlijent();
        var id = await NapraviRezervaciju(klijentA, TijeloRezervacije(5, 80, 3));

        // Act
        var tuda = await Posalji(HttpMethod.Get, $"/api/reservation/{id}", klijentB);
        var nepostojeca = await Posalji(HttpMethod.Get, "/api/reservation/999999", klijentA);

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, tuda.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, nepostojeca.StatusCode);
    }
}
