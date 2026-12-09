using Npgsql;
using Testcontainers.PostgreSql;

namespace CharterBackend.IntegrationTests.Baza;

// Pokreće pravi PostgreSQL 18 u Dockeru (ista slika kao db/Dockerfile) i nad njim izvodi
// obje skripte iz db/. Kontejner se stvara jednom po testnoj klasi i briše se na kraju.
public sealed class PostgresBaza : IAsyncLifetime
{
    private readonly PostgreSqlContainer _kontejner = new PostgreSqlBuilder("postgres:18.6-alpine").Build();

    public string ConnectionString => _kontejner.GetConnectionString();

    public async ValueTask InitializeAsync()
    {
        await _kontejner.StartAsync();

        await IzvrsiSkriptu("1-charter-database-setup.sql");
        await IzvrsiSkriptu("2-charter-database-values.sql");
    }

    public ValueTask DisposeAsync() => _kontejner.DisposeAsync();

    public async Task<NpgsqlConnection> OtvoriVezu()
    {
        var veza = new NpgsqlConnection(ConnectionString);
        await veza.OpenAsync();
        return veza;
    }

    private async Task IzvrsiSkriptu(string naziv)
    {
        var sql = await File.ReadAllTextAsync(Path.Combine(DirektorijDb(), naziv));
        await using var veza = await OtvoriVezu();
        await using var naredba = new NpgsqlCommand(sql, veza);
        await naredba.ExecuteNonQueryAsync();
    }

    // Traži mapu db/ penjući se od mape u kojoj se izvodi test (bin/Debug/net10.0) prema korijenu repozitorija
    private static string DirektorijDb()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir != null; dir = dir.Parent)
        {
            var kandidat = Path.Combine(dir.FullName, "db");
            if (File.Exists(Path.Combine(kandidat, "1-charter-database-setup.sql")))
                return kandidat;
        }
        throw new DirectoryNotFoundException("Mapa db/ s SQL skriptama nije pronađena.");
    }
}
