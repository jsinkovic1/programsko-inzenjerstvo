using System.Net;
using System.Text.Json;
using CharterBackend.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace CharterBackend.IntegrationTests.Api;

// Javne rute kataloga: plovila, pretraga, luke i vrste plovila.
// Očekivane vrijednosti računaju se iz baze, a ne pišu fiksno, jer se seed podaci proširuju.
[Collection(ApiKolekcija.Naziv)]
public class KatalogApiTests(CharterApiFactory factory)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private async Task<long> Broj(string sql)
    {
        await using var veza = await factory.Baza.OtvoriVezu();
        await using var naredba = new NpgsqlCommand(sql, veza);
        return (long)(await naredba.ExecuteScalarAsync(Ct))!;
    }

    private async Task<JsonElement> DohvatiJson(string url)
    {
        var odgovor = await factory.NoviKlijent().GetAsync(url, Ct);
        Assert.Equal(HttpStatusCode.OK, odgovor.StatusCode);
        return JsonDocument.Parse(await odgovor.Content.ReadAsStringAsync(Ct)).RootElement;
    }

    private static HashSet<string> NaziviPolja(JsonElement objekt) =>
        objekt.EnumerateObject().Select(p => p.Name).ToHashSet();

    [Fact(DisplayName = "IT-01: svi entiteti iz AppDbContext-a čitljivi su nad pravom shemom")]
    public async Task IT01_SviEntiteti_CitljiviNadShemom()
    {
        // Arrange: AppDbContext kakav koristi backend (ista konfiguracija iz Program.cs)
        using var opseg = factory.Services.CreateScope();
        var ctx = opseg.ServiceProvider.GetRequiredService<AppDbContext>();

        // Act: za svaki entitet pročitaj jedan redak; EF tada traži svaki mapirani stupac u bazi
        var pogreske = new List<string>();
        foreach (var tip in ctx.Model.GetEntityTypes().Where(t => !t.HasSharedClrType))
        {
            try
            {
                var upit = (IQueryable<object>)typeof(DbContext).GetMethod(nameof(DbContext.Set), Type.EmptyTypes)!
                    .MakeGenericMethod(tip.ClrType).Invoke(ctx, null)!;
                await upit.Take(1).ToListAsync(Ct);
            }
            catch (Exception ex)
            {
                pogreske.Add($"{tip.ClrType.Name}: {ex.GetBaseException().Message}");
            }
        }

        // Assert: model i shema iz db/1-charter-database-setup.sql su usklađeni
        Assert.True(pogreske.Count == 0, "Neusklađeni entiteti:\n" + string.Join("\n", pogreske));
    }

    [Fact(DisplayName = "IT-02: GET /api/plovilo vraća sva plovila s poljima koja frontend čita")]
    public async Task IT02_Plovila_UgovorSFrontendom()
    {
        // Act
        var plovila = await DohvatiJson("/api/plovilo");

        // Assert: sva plovila iz baze
        Assert.Equal(await Broj("SELECT count(*) FROM plovilo"), plovila.GetArrayLength());

        // Assert: nazivi polja koje koriste Details.jsx, BoatCard.jsx, Vessel.jsx i models/Vessel.js,
        // te oprema i fotografije plovila (admin panel i stranica plovila)
        var ocekivano = new HashSet<string>
        {
            "idplovila", "nazivplovila", "godinaproizvodnje", "kapacitet", "brojkabina", "brojlezajeva",
            "model", "dnevnacijenanajma", "idluke", "idtipaplovila", "idproizvodaca",
            "idopreme", "fotografije"
        };
        Assert.Equal(ocekivano, NaziviPolja(plovila[0]));

        // Assert: oprema svakog plovila odgovara vezama u tablici imaopremu (popunjava je Include u upitu)
        var opremaIzBaze = await OpremaPoPlovilu();
        foreach (var plovilo in plovila.EnumerateArray())
        {
            var id = plovilo.GetProperty("idplovila").GetInt32();
            var oprema = plovilo.GetProperty("idopreme").EnumerateArray().Select(o => o.GetInt32()).Order().ToList();
            Assert.Equal(opremaIzBaze.GetValueOrDefault(id, []), oprema);

            // Fotografije: svaka ima ID, adresu i oznaku glavne; glavna je najviše jedna i dolazi prva
            var fotografije = plovilo.GetProperty("fotografije").EnumerateArray().ToList();
            Assert.All(fotografije, f =>
                Assert.Equal(new HashSet<string> { "idfotografije", "url", "glavnaslika" }, NaziviPolja(f)));
            var glavne = fotografije.Count(f => f.GetProperty("glavnaslika").GetBoolean());
            Assert.True(glavne <= 1, $"Plovilo {id} ima {glavne} glavne fotografije");
            if (glavne == 1)
                Assert.True(fotografije[0].GetProperty("glavnaslika").GetBoolean());
        }
    }

    // ID-evi opreme po plovilu, poredani uzlazno
    private async Task<Dictionary<int, List<int>>> OpremaPoPlovilu()
    {
        await using var veza = await factory.Baza.OtvoriVezu();
        await using var naredba = new NpgsqlCommand("SELECT idplovila, idopreme FROM imaopremu ORDER BY idplovila, idopreme", veza);
        await using var citac = await naredba.ExecuteReaderAsync(Ct);
        var rezultat = new Dictionary<int, List<int>>();
        while (await citac.ReadAsync(Ct))
        {
            var idPlovila = citac.GetInt32(0);
            if (!rezultat.TryGetValue(idPlovila, out var popis))
                rezultat[idPlovila] = popis = [];
            popis.Add(citac.GetInt32(1));
        }
        return rezultat;
    }

    [Theory(DisplayName = "IT-03: GET /api/plovilo/{id} vraća plovilo ili 404")]
    [InlineData("/api/plovilo/1", HttpStatusCode.OK)]
    [InlineData("/api/plovilo/999999", HttpStatusCode.NotFound)]
    [InlineData("/api/plovilo/abc", HttpStatusCode.NotFound)]   // ruta {id:int} ne odgovara
    public async Task IT03_PloviloPoId(string url, HttpStatusCode ocekivano)
    {
        // Act
        var odgovor = await factory.NoviKlijent().GetAsync(url, Ct);
        var tijelo = await odgovor.Content.ReadAsStringAsync(Ct);

        // Assert
        Assert.Equal(ocekivano, odgovor.StatusCode);
        if (url.EndsWith("/1"))
            Assert.Equal(1, JsonDocument.Parse(tijelo).RootElement.GetProperty("idplovila").GetInt32());
        if (url.EndsWith("/999999"))
            Assert.Equal("Plovilo nije pronađeno", tijelo);
    }

    [Fact(DisplayName = "IT-04: pretraga po nazivu tolerira tipfeler, odbija prazan upit i ne vraća nepovezano")]
    public async Task IT04_PretragaPoNazivu()
    {
        var klijent = factory.NoviKlijent();

        // Tipfeler: „Morska Vla” → „Morska Vila”
        var pogodci = await DohvatiJson("/api/plovilo/search?name=Morska%20Vla");
        Assert.Contains(pogodci.EnumerateArray(), p => p.GetProperty("nazivplovila").GetString() == "Morska Vila");

        // Bez parametra name → 400 (obavezan parametar)
        Assert.Equal(HttpStatusCode.BadRequest, (await klijent.GetAsync("/api/plovilo/search", Ct)).StatusCode);

        // Nepovezan niz ispod praga sličnosti → prazan popis
        Assert.Equal(0, (await DohvatiJson("/api/plovilo/search?name=qxzjwv")).GetArrayLength());
    }

    [Fact(DisplayName = "IT-05: luke, vrste plovila, proizvođači, oprema i usluge vraćaju se s poljima koja frontend čita")]
    public async Task IT05_LukeIVrstePlovila()
    {
        // Luke: sve iz baze, s koordinatama za kartu
        var luke = await DohvatiJson("/api/luka");
        Assert.Equal(await Broj("SELECT count(*) FROM luka"), luke.GetArrayLength());
        Assert.Equal(new HashSet<string> { "idluke", "nazivluke", "mjesto", "latituda", "longituda" }, NaziviPolja(luke[0]));

        // Jedna luka i nepostojeća luka
        Assert.Equal(1, (await DohvatiJson("/api/luka/1")).GetProperty("idluke").GetInt32());
        var nepostojeca = await factory.NoviKlijent().GetAsync("/api/luka/999999", Ct);
        Assert.Equal(HttpStatusCode.NotFound, nepostojeca.StatusCode);
        Assert.Equal("Luka nije pronađena", await nepostojeca.Content.ReadAsStringAsync(Ct));

        // Vrste plovila za filtar (Details.jsx i Map.jsx čitaju nazivtipaplovila)
        var vrste = await DohvatiJson("/api/plovilo/tipplovila");
        Assert.Equal(await Broj("SELECT count(*) FROM tipplovila"), vrste.GetArrayLength());
        Assert.Equal(new HashSet<string> { "idtipaplovila", "nazivtipaplovila" }, NaziviPolja(vrste[0]));

        // Proizvođači za obrazac plovila (Admin.jsx čita idproizvodaca i nazivproizvodaca)
        var proizvodaci = await DohvatiJson("/api/plovilo/proizvodac");
        Assert.Equal(await Broj("SELECT count(*) FROM proizvodac"), proizvodaci.GetArrayLength());
        Assert.Equal(new HashSet<string> { "idproizvodaca", "nazivproizvodaca" }, NaziviPolja(proizvodaci[0]));

        // Dodatna oprema i usluge za odabir pri rezervaciji (ReservationModal.jsx)
        var oprema = await DohvatiJson("/api/oprema");
        Assert.Equal(await Broj("SELECT count(*) FROM oprema"), oprema.GetArrayLength());
        Assert.Equal(new HashSet<string> { "idopreme", "nazivOpreme", "cijenaNajma" }, NaziviPolja(oprema[0]));

        var usluge = await DohvatiJson("/api/usluge");
        Assert.Equal(await Broj("SELECT count(*) FROM usluga"), usluge.GetArrayLength());
        Assert.Equal(new HashSet<string> { "idusluge", "nazivusluge", "cijenausluge", "potrebnaSpecijalnost" }, NaziviPolja(usluge[0]));
    }
}
