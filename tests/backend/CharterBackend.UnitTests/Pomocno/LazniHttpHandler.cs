namespace CharterBackend.UnitTests.Pomocno;

// Zamjena za vanjski HTTP servis: vraća zadani odgovor (ili baca zadanu iznimku)
// i bilježi svaki pozvani URL, pa test vidi koliko je puta servis stvarno pozvan.
public sealed class LazniHttpHandler(Func<HttpResponseMessage> odgovor) : HttpMessageHandler
{
    public List<Uri> PozvaniUrlovi { get; } = [];

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage zahtjev, CancellationToken ct)
    {
        PozvaniUrlovi.Add(zahtjev.RequestUri!);
        return Task.FromResult(odgovor());
    }
}
