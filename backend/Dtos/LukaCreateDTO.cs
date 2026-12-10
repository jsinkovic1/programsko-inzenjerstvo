namespace CharterBackend.Dtos
{
    public class LukaCreateDTO
    {
        public string Nazivluke { get; set; } = null!;

        public string Mjesto { get; set; } = null!;

        public decimal Latituda { get; set; }

        public decimal Longituda { get; set; }
    }
}
