using System;
using System.Collections.Generic;

namespace CharterBackend.Models;

public partial class Usluga
{
    public int Idusluge { get; set; }

    public string Nazivusluge { get; set; } = null!;

    public decimal Cijenausluge { get; set; }

    public string? PotrebnaSpecijalnost { get; set; }

    public virtual ICollection<Imadodatneusluge> DodatneUsluge { get; set; } = new List<Imadodatneusluge>();
}
