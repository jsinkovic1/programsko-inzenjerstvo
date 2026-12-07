using CharterBackend.Mappers;
using CharterBackend.Models;

namespace CharterBackend.UnitTests.Mappers;

public class PloviloMapperTests
{
    [Fact(DisplayName = "CT-01: ToPloviloDTO prenosi sva polja plovila")]
    public void CT01_ToPloviloDTO_PrenosiSvaPolja()
    {
        // Arrange: svako polje ima drukčiju vrijednost, da se uhvati i zamjena dvaju polja
        var plovilo = new Plovilo
        {
            Idplovila = 1,
            Nazivplovila = "Morska Vila",
            Godinaproizvodnje = 2022,
            Kapacitet = 8,
            Brojkabina = 3,
            Brojlezajeva = 6,
            Model = "Oceanis 40.1",
            Dnevnacijenanajma = 1234.56m,
            Idluke = 4,
            Idtipaplovila = 5,
            Idproizvodaca = 7
        };

        // Act
        var dto = plovilo.ToPloviloDTO();

        // Assert
        Assert.Equal(1, dto.Idplovila);
        Assert.Equal("Morska Vila", dto.Nazivplovila);
        Assert.Equal(2022, dto.Godinaproizvodnje);
        Assert.Equal(8, dto.Kapacitet);
        Assert.Equal(3, dto.Brojkabina);
        Assert.Equal(6, dto.Brojlezajeva);
        Assert.Equal("Oceanis 40.1", dto.Model);
        Assert.Equal(1234.56m, dto.Dnevnacijenanajma);
        Assert.Equal(4, dto.Idluke);
        Assert.Equal(5, dto.Idtipaplovila);
        Assert.Equal(7, dto.Idproizvodaca);
    }
}