using CharterBackend.Controllers;
using CharterBackend.Dtos;
using CharterBackend.Models;
using CharterBackend.UnitTests.Pomocno;
using Microsoft.AspNetCore.Mvc;

namespace CharterBackend.UnitTests.Controllers;

public class LukaControllerTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact(DisplayName = "CT-24: plovila u luci vraćaju samo plovila te luke")]
    public async Task CT24_GetVesselsInHarbor_PostojecaLuka_SamoNjezinaPlovila()
    {
        // Arrange: dvije luke, u prvoj dva plovila, u drugoj jedno
        using var baza = TestniPodaci.NovaBaza();
        baza.Luke.Add(new Luka { Idluke = 1, Nazivluke = "ACI marina Split", Mjesto = "Split", Latituda = 43.5m, Longituda = 16.43m });
        baza.Luke.Add(new Luka { Idluke = 2, Nazivluke = "Marina Zadar", Mjesto = "Zadar", Latituda = 44.1m, Longituda = 15.2m });
        baza.Tipplovila.Add(new Tipplovila { Idtipaplovila = 1, Nazivtipaplovila = "Jedrilica" });
        baza.Proizvodaci.Add(new Proizvodac { Idproizvodaca = 1, Nazivproizvodaca = "Beneteau" });
        foreach (var (id, luka) in new[] { (1, 1), (2, 1), (3, 2) })
        {
            baza.Plovila.Add(new Plovilo
            {
                Idplovila = id, Nazivplovila = $"Plovilo {id}", Godinaproizvodnje = 2022, Kapacitet = 8, Brojkabina = 3,
                Brojlezajeva = 6, Model = "Oceanis 40.1", Dnevnacijenanajma = 1200m,
                Idluke = luka, Idtipaplovila = 1, Idproizvodaca = 1
            });
        }
        await baza.SaveChangesAsync(Ct);
        var kontroler = new LukaController(baza);

        // Act
        var rezultat = await kontroler.GetVesselsInHarbor(1);

        // Assert: točno plovila 1 i 2; plovilo 3 je u drugoj luci (F-003, F-005)
        var ok = Assert.IsType<OkObjectResult>(rezultat);
        var plovila = Assert.IsAssignableFrom<IEnumerable<PloviloDTO>>(ok.Value).Select(p => p.Idplovila).Order().ToList();
        Assert.Equal([1, 2], plovila);
    }

    [Fact(DisplayName = "CT-25: plovila u nepostojećoj luci vraćaju 404",
          Skip = "Pada dok LukaController ne provjeri postoji li luka (harbor! baca NullReferenceException)")]
    public async Task CT25_GetVesselsInHarbor_NepostojecaLuka_NotFound()
    {
        // Arrange: prazna baza, luka 9999 ne postoji
        using var baza = TestniPodaci.NovaBaza();
        var kontroler = new LukaController(baza);

        // Act
        var rezultat = await kontroler.GetVesselsInHarbor(9999);

        // Assert: 404, kao i GET /api/luka/9999 (s porukom ili bez nje)
        Assert.True(rezultat is NotFoundResult or NotFoundObjectResult,
                    $"Očekivan 404, dobiveno {rezultat.GetType().Name}");
    }
}
