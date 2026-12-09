using System;
using System.Collections.Generic;

namespace CharterBackend.Models;

public partial class Oprema
{
    public int Idopreme { get; set; }

    public string Nazivopreme { get; set; } = null!;

    public decimal Cijenanajma { get; set; }

    public virtual ICollection<Plovilo> Plovila { get; set; } = new List<Plovilo>();

    public virtual ICollection<Imadodatnuopremu> DodatnaOprema { get; set; } = new List<Imadodatnuopremu>();
}
