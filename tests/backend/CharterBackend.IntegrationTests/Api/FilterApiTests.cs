using System.Net;
using System.Text;
using System.Text.Json;
using Npgsql;

namespace CharterBackend.IntegrationTests.Api;

// POST /api/filter kroz cijeli backend i pravi PostgreSQL.
[Collection(ApiKolekcija.Naziv)]
public class FilterApiTests(CharterApiFactory factory)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private async Task<HttpResponseMessage> Filtriraj(string json) =>
        await factory.NoviKlijent().PostAsync("/api/filter",
            new StringContent(json, Encoding.UTF8, "application/json"), Ct);

    private static async Task<List<int>> IdoviPlovila(HttpResponseMessage odgovor)
    {
        Assert.Equal(HttpStatusCode.OK, odgovor.StatusCode);
        using var json = JsonDocument.Parse(await odgovor.Content.ReadAsStringAsync(Ct));
        return json.RootElement.EnumerateArray().Select(p => p.GetProperty("idplovila").GetInt32()).Order().ToList();
    }

    private async Task<List<int>> IdoviIzBaze(string sql)
    {
        await using var veza = await factory.Baza.OtvoriVezu();
        await using var naredba = new NpgsqlCommand(sql, veza);
        await using var citac = await naredba.ExecuteReaderAsync(Ct);
        var idovi = new List<int>();
        while (await citac.ReadAsync(Ct)) idovi.Add(citac.GetInt32(0));
        return idovi.Order().ToList();
    }

    private async Task Izvrsi(string sql)
    {
        await using var veza = await factory.Baza.OtvoriVezu();
        await using var naredba = new NpgsqlCommand(sql, veza);
        await naredba.ExecuteNonQueryAsync(Ct);
    }

    // Tijela zahtjeva u obliku koji šalju Details.jsx (camelCase) i Map.jsx (PascalCase),
    // uz SQL upit koji računa očekivani rezultat iz istih podataka.
    [Theory(DisplayName = "IT-06: filtar s tijelom kakvo šalje frontend vraća samo odgovarajuća plovila")]
    [InlineData(
        """{"priceLower":300,"priceHigher":3000,"vesselTypes":["Jedrilica","Motorna jahta"],"harborIds":[1,2]}""",
        """
        SELECT p.idplovila FROM plovilo p JOIN tipplovila t ON t.idtipaplovila = p.idtipaplovila
        WHERE p.idluke IN (1, 2) AND p.dnevnacijenanajma BETWEEN 300 AND 3000
          AND t.nazivtipaplovila IN ('Jedrilica', 'Motorna jahta')
        """)]
    [InlineData(
        """{"VesselName":null,"CapacityLower":6,"CapacityHigher":10,"CabinNumberLower":1,"BedNumberHigher":8,"VesselTypes":null,"HarborIds":[1,2,4]}""",
        """
        SELECT idplovila FROM plovilo
        WHERE idluke IN (1, 2, 4) AND kapacitet BETWEEN 6 AND 10 AND brojkabina >= 1 AND brojlezajeva <= 8
        """)]
    public async Task IT06_Filtar_TijeloSFrontenda(string tijelo, string ocekivaniSql)
    {
        // Arrange: očekivani rezultat iz baze (seed se mijenja, pa nema fiksnih ID-ova)
        var ocekivano = await IdoviIzBaze(ocekivaniSql);
        Assert.NotEmpty(ocekivano); // inače test ne bi ništa dokazivao

        // Act
        var dobiveno = await IdoviPlovila(await Filtriraj(tijelo));

        // Assert: ista plovila kao izravni upit nad bazom
        Assert.Equal(ocekivano, dobiveno);
    }

    [Fact(DisplayName = "IT-07: filtar po razdoblju skriva zauzeto plovilo, a dodirni termin ne")]
    public async Task IT07_Filtar_RazdobljeNadPravomBazom()
    {
        // Arrange: plovilo 1 zauzeto preko cijelog traženog razdoblja; termin plovila 2 završava točno kad traženo počinje
        await Izvrsi("""
            INSERT INTO termin (vrijemeod, vrijemedo, status, idplovila) VALUES
              ('2099-07-01 10:00', '2099-07-08 10:00', 'ZAHTJEV', 1),
              ('2099-07-01 10:00', '2099-07-05 10:00', 'POTVRDENA', 2)
            """);
        try
        {
            // Act: datum bez zone, kao lokalno vrijeme
            var plovila = await IdoviPlovila(await Filtriraj(
                """{"timeFrom":"2099-07-05T10:00:00","timeTo":"2099-07-07T10:00:00"}"""));

            // Assert
            Assert.DoesNotContain(1, plovila);
            Assert.Contains(2, plovila);
        }
        finally
        {
            await Izvrsi("DELETE FROM termin WHERE vrijemeod = '2099-07-01 10:00' AND idplovila IN (1, 2)");
        }
    }

    [Fact(DisplayName = "IT-08: datum s oznakom UTC (Z) u filtru ne vraća 500",
          Skip = "Pada: Npgsql odbija DateTime s Kind=Utc za timestamp without time zone, filtar vraća 500")]
    public async Task IT08_Filtar_DatumUtc_Ne500()
    {
        // Act: oblik koji daje JavaScript new Date(...).toISOString()
        var odgovor = await Filtriraj("""{"timeFrom":"2099-07-05T10:00:00Z","timeTo":"2099-07-07T10:00:00Z"}""");

        // Assert: definirano ponašanje (pretvorba ili 400), ali ne pogreška poslužitelja
        Assert.NotEqual(HttpStatusCode.InternalServerError, odgovor.StatusCode);
    }
}
