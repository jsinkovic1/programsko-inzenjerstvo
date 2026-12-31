using CharterBackend.Data;
using CharterBackend.Options;
using CharterBackend.Services;
using CharterBackend.Services.Interfaces;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.Google;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.IdentityModel.Tokens;
using Npgsql;
using System.Data.Common;
using System.Security.Claims;
using System.Text;

var builder = WebApplication.CreateBuilder(args);
builder.Configuration.AddJsonFile(
    Path.Combine(AppContext.BaseDirectory, "appsettings.json"),
    optional: true, reloadOnChange: false);


// Add services to the container
builder.Services.AddControllers();
builder.Services.AddOpenApi();

string dataSourceString =
    $"Host={Environment.GetEnvironmentVariable("HOST_ADDRESS")};" +
    $"Port={Environment.GetEnvironmentVariable("HOST_PORT")};" +
    $"Database={Environment.GetEnvironmentVariable("DATABASE_NAME")};" +
    $"Username={Environment.GetEnvironmentVariable("DATABASE_USER")};" +
    $"Password={Environment.GetEnvironmentVariable("DATABASE_PASSWORD")}";

var dataSource = new NpgsqlDataSourceBuilder(dataSourceString).Build();

builder.Services.AddDbContext<AppDbContext>(e =>
    e.UseNpgsql(dataSource));
builder.Services.AddCors(options =>
{
    options.AddPolicy(name: "Default",
        policy =>
        {
            policy.WithOrigins("http://localhost:5173", "http://localhost:8080", "https://charterly.site")
                .AllowAnyHeader().AllowAnyMethod().AllowCredentials();
        });
});

// Proslijeđena zaglavlja omogućuju ispravno prepoznavanje izvornog protokola i IP adrese iza proxyja
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders =
        ForwardedHeaders.XForwardedFor |
        ForwardedHeaders.XForwardedProto |
        ForwardedHeaders.XForwardedHost;
});

// Registriraju se pomoć za HTTP kontekst i aplikacijski servisi s dosegom jednog zahtjeva
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<IAuthTokenProcessor, AuthTokenProcessor>();
builder.Services.AddScoped<IAccountService, AccountService>();
builder.Services.AddScoped<IReservationService, ReservationService>();
builder.Services.AddScoped<IWorkerAssignmentService, WorkerAssignmentService>();

builder.Services.AddHostedService<BackgroundReservationService>();
builder.Services.AddHostedService<BackgroundReservationMonitor>();
builder.Services.AddHostedService<ReservationStatusBackgroundService>();

// Registrira se Cache za privremeno spremanje meteoroloških podataka
builder.Services.AddMemoryCache();

// Registrira se HttpClient za pristup vanjskom meteorološkom servisu s konfiguriranom baznom adresom i vremenom čekanja
builder.Services.AddHttpClient<IWeatherService, WeatherService>(client =>
{
    client.BaseAddress = new Uri(builder.Configuration["Meteo:BaseUrl"] ?? throw new InvalidOperationException("Meteo:BaseUrl nije postavljen"));
    client.Timeout = TimeSpan.FromSeconds(10);
});

//definiranje JWT postavki iz konfiguracije
var jwtOptions = new JwtOptions
{
    Issuer = builder.Configuration["Jwt:Issuer"] ?? "CharterBackend",
    Audience = builder.Configuration["Jwt:Audience"] ?? "CharterFrontend",
    Secret = builder.Configuration["Jwt:Secret"]
        ?? throw new InvalidOperationException("Jwt:Secret nije postavljen")
};

// registrira se JwtOptions kao singleton kako bi bio dostupan kroz cijelu aplikaciju
builder.Services.AddSingleton(jwtOptions);

// Postavlja se JWT kao zadana shema za autentikaciju i izazivanje prijave
builder.Services.AddAuthentication(opt =>
{
    opt.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    opt.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;

}).AddCookie().AddGoogle(options =>
{
    // Google OAuth podaci učitavaju se iz secretsa
    var clientId = Environment.GetEnvironmentVariable("GOOGLE_CLIENT_ID");

    if (clientId == null)
    {
        throw new ArgumentNullException(nameof(clientId));
    }

    var clientSecret = Environment.GetEnvironmentVariable("GOOGLE_CLIENT_SECRET");

    if (clientSecret == null)
    {
        throw new ArgumentNullException(nameof(clientSecret));
    }

    // Dodaje se parametar "prompt=select_account" kako bi se korisniku omogućilo odabiranje računa prilikom prijave
    options.Events.OnRedirectToAuthorizationEndpoint = ctx =>
    {
        ctx.Response.Redirect(ctx.RedirectUri + "&prompt=select_account");
        return Task.CompletedTask;
    };

    options.ClientId = clientId;
    options.ClientSecret = clientSecret;
    options.SignInScheme = CookieAuthenticationDefaults.AuthenticationScheme;

}).AddJwtBearer(options =>
{
    // Za prihvaćanje tokena provjeravaju se izdavatelj, publika, rok trajanja i potpis
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ValidIssuer = jwtOptions.Issuer,
        ValidAudience = jwtOptions.Audience,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtOptions.Secret))
    };

    options.Events = new JwtBearerEvents
    {
        // Token se čita iz ACCESS_TOKEN kolačića
        OnMessageReceived = context =>
        {
            context.Token = context.Request.Cookies["ACCESS_TOKEN"];
            return Task.CompletedTask;
        },
        // Provjerava se postoji li korisnik u bazi podataka i je li aktivan
        OnTokenValidated = async context =>
        {
            var userIdClaim = context.Principal?.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (!int.TryParse(userIdClaim, out int userId))
            {
                context.Fail("Nevažeći token");
                return;
            }

            var dbContext = context.HttpContext.RequestServices.GetRequiredService<AppDbContext>();
            var uloga = await dbContext.Korisnici.AsNoTracking()
                                                 .Where(k => k.Idkorisnika == userId && k.Aktivan == true)
                                                 .Select(k => k.Uloga)
                                                 .FirstOrDefaultAsync();

            if (uloga == null)
            {
                context.Fail("Korisnik ne postoji ili nije aktivan");
                return;
            }

            var identity = (ClaimsIdentity)context.Principal!.Identity!;

            foreach (var claim in identity.FindAll(identity.RoleClaimType).ToList())
                identity.RemoveClaim(claim);

            identity.AddClaim(new Claim(identity.RoleClaimType, uloga));
        } 
    };
});

builder.Services.AddHttpsRedirection(options =>
{
    options.RedirectStatusCode = 307;
    options.HttpsPort = 5201;
});

builder.WebHost.UseUrls("https://*:5201/");

var app = builder.Build();

app.UseForwardedHeaders();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();
app.UseCors("Default");

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();