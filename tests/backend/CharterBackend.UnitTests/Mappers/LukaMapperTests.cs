using CharterBackend.Mappers;
using CharterBackend.Models;

namespace CharterBackend.UnitTests.Mappers;

public class LukaMapperTests
{
    [Fact(DisplayName = "CT-02: ToLukaDTO prenosi naziv, mjesto i koordinate bez gubitka decimala")]
    public void CT02_ToLukaDTO_PrenosiSvaPolja()
    {
        // Arrange: koordinate sa 6 decimala, kao u bazi (NUMERIC(9,6))
        var luka = new Luka
        {
            Idluke = 3,
            Nazivluke = "ACI marina Split",
            Mjesto = "Split",
            Latituda = 43.502501m,
            Longituda = 16.431667m
        };

        // Act
        var dto = luka.ToLukaDTO();

        // Assert
        Assert.Equal(3, dto.Idluke);
        Assert.Equal("ACI marina Split", dto.Nazivluke);
        Assert.Equal("Split", dto.Mjesto);
        Assert.Equal(43.502501m, dto.Latituda);
        Assert.Equal(16.431667m, dto.Longituda);
    }
}
