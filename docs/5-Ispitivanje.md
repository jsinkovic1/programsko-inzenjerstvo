# 5. Ispitivanje

**Stanje:** poglavlje opisuje automatska ispitivanja koja postoje u repozitoriju: jedinična ispitivanja backenda (CT), ispitivanja baze podataka (DB), ispitivanja API-ja (IT) i jedinična ispitivanja komponenti frontenda (FE). Sva se pokreću automatski u kontinuiranoj integraciji. Sustavska (E2E) i nefunkcijska ispitivanja još nisu provedena i navedena su u 5.4 kao ograničenje.

## 5.1 Pristup ispitivanju

**Pristup ispitivanju:** Aplikacija se ispituje na četiri razine. Svaka odgovara na drugo pitanje:

| Razina | Što provjerava | Alati | Gdje je kod |
| --- | --- | --- | --- |
| **Jedinična (CT)** | Pravila u servisima, kontrolerima i mapperima, izolirano od baze i mreže: izrada JWT-a i kolačića, prijava Google računom, provjera povratne adrese, deaktivacija računa, nazivi uloga u `[Authorize]`, logika filtra, izračun cijene i pravila rezervacija (izrada, izmjena, otkazivanje), dohvat vremenske prognoze | xUnit v3, NSubstitute (lažni servisi), EF Core InMemory, lažni `HttpMessageHandler` umjesto vanjskog meteorološkog servisa | [`tests/backend/CharterBackend.UnitTests`](../tests/backend/CharterBackend.UnitTests) |
| **Baza podataka (DB)** | Pravila koja provodi sama baza: `EXCLUDE` nad terminima, CHECK ograničenja i okidači, te izvodivost skripti iz `db/` | xUnit v3, Testcontainers (PostgreSQL 18 u Dockeru), Npgsql | [`tests/backend/CharterBackend.IntegrationTests/Baza`](../tests/backend/CharterBackend.IntegrationTests/Baza) |
| **API (IT)** | Cijeli backend kroz HTTP: usmjeravanje, JWT middleware i `[Authorize]`, čitanje JSON-a, EF Core nad pravom shemom, statusni kodovi i nazivi JSON polja koje čita frontend | xUnit v3, `WebApplicationFactory`, Testcontainers | [`tests/backend/CharterBackend.IntegrationTests/Api`](../tests/backend/CharterBackend.IntegrationTests/Api) |
| **Komponente frontenda (FE)** | React komponente i stranice uz lažni API: prikaz podataka, poslani zahtjevi, reakcija na korisnikove radnje, prijava i odjava u zaglavlju, ponašanje kad API ne uspije | Vitest, React Testing Library, jsdom, MSW (lažni odgovori API-ja) | uz komponente: [`frontend/src`](../frontend/src) (`*.test.jsx`, `*.test.js`) |

**Kako su odabrani slučajevi.** Uz normalne slučajeve odabrane su granične vrijednosti i neuspjesi koji otkrivaju različita ponašanja:
- granice razdoblja `[od, do)` (CT-21, DB-03);
- otkazani termin u odnosu na aktivne (CT-19, CT-20, DB-04, DB-05);
- povratne adrese koje izgledaju kao naša domena, a nisu (CT-11);
- istekao token i token potpisan drugim ključem (IT-09);
- istodobni zahtjevi za isti termin (DB-09);
- vrijednosti klizača izvan raspona (FE-03) i točan sadržaj zahtjeva koji frontend šalje filtru (FE-14);
- broj dana najma oko granice od 24 sata (CT-26) i rok otkazivanja 24 sata prije početka najma (CT-33);
- granice razdoblja za koje se traži prognoza, 92 dana unatrag i 15 dana unaprijed (CT-38);
- kvar i nepotpun odgovor vanjskog meteorološkog servisa (CT-36, CT-37, CT-39).

Gdje je moguće, slučaj ima i **pozitivni par**, da ispitivanje uhvati i pogrešku koja blokira previše. Primjer: CT-11 provjerava da se tuđa adresa odbija, a CT-12 da se naša prihvaća; CT-25 provjerava nepostojeću luku, a CT-24 da postojeća vraća samo svoja plovila; CT-28 uz neispravne zahtjeve provjerava i da se ispravan prihvaća; CT-38 uz odbijene raspone provjerava i da se granični prihvaćaju.

**Testni podaci i izolacija.**
- Jedinična ispitivanja: svaki test dobiva novu, praznu InMemory bazu. Ispitivanja rezervacija rezultat provjeravaju novim kontekstom nad istom bazom, pa vide ono što je stvarno spremljeno. Datumi su relativni prema današnjem danu, jer servis rezervacija termine uspoređuje s trenutnim vremenom.
- Ispitivanja prognoze ne pozivaju vanjski servis: lažni `HttpMessageHandler` (`UnitTests/Pomocno/LazniHttpHandler.cs`) vraća zadani odgovor u obliku Open-Meteo i bilježi svaki poziv.
- DB i API ispitivanja: pokreće se svježi PostgreSQL nad kojim se izvode `db/1-charter-database-setup.sql` i `db/2-charter-database-values.sql`, iste skripte kao `db/Dockerfile`.
- DB ispitivanja rade u transakciji koja se poništava. Iznimka je DB-09, koji briše svoje zapise.
- API ispitivanja računaju očekivani rezultat izravnim SQL upitom nad istom bazom, pa ostaju ispravna kad se seed podaci prošire. API ispitivanja dijele bazu, pa svako ispitivanje rezervacija koristi svoje plovilo i razdoblje daleko u budućnosti.
- Ispitivanja frontenda koriste MSW: zadani lažni odgovori API-ja nalaze se u `frontend/src/test/handlers.js`, a pojedini test ih po potrebi zamjenjuje. Poziv rute bez lažnog odgovora ruši test. Leaflet karta i galerija slika u ispitivanjima su zamijenjene praznim komponentama, jer se u jsdom-u ne mogu iscrtati.

**Prijava u ispitivanjima.** Stvarna Google prijava se ne automatizira. API ispitivanja upisuju korisnika željene uloge u bazu i izrađuju mu JWT istim `AuthTokenProcessor`-om kao backend, ali s testnim ključem. Backend za to nema nikakvu posebnu testnu rutu.

**Ispitivanja koja pokazuju otvorene nedostatke.** Takav test u kodu je označen kao preskočen (`Skip` u xUnitu, `test.skip` u Vitestu) uz opis razloga. Tako se izvođenje ne prekida, a nedostatak ostaje vidljiv u izvještaju. Ishod tih slučajeva u tablici 5.2 dobiven je izvođenjem bez oznake preskakanja. Svaki takav nedostatak prijavljuje se kao issue po predlošku **Bug** (`.github/ISSUE_TEMPLATE/bug.yml`), s ID-om testa koji ga pokazuje. Tko ispravi nedostatak, u istom PR-u uklanja oznaku preskakanja, a test tada mora proći.

**Lokalno pokretanje:**
```bash
dotnet test --solution backend/CharterBackend.slnx   # CT, DB, IT (DB i IT zahtijevaju pokrenut Docker)
cd frontend && npm test                              # FE
```

**Kontinuirana integracija.** Workflow [`.github/workflows/ci.yml`](../.github/workflows/ci.yml) pokreće sva ispitivanja:
- **okidači:** svaki push u bilo koju granu (autor vidi pogrešku prije otvaranja PR-a) i svaki pull request (ispituje se grana spojena s trenutnim `main`-om);
- **posao `backend`:** `dotnet test --solution backend/CharterBackend.slnx`, dakle CT, DB i IT; PostgreSQL za DB i IT pokreće Testcontainers na GitHubovom runneru;
- **posao `frontend`:** `npm ci`, `npm test` (FE) i `npm run build`;
- novi push u istu granu prekida prethodno izvođenje te grane.

Statička provjera koda (`npm run lint`) još nije uključena, jer postojeći kod ima neispravljene greške lint-a (5.4). Sustavska ispitivanja (E2E) bit će dodana kao zaseban posao koji se izvodi samo na pull requestu.

## 5.2 Ispitni slučajevi

Ishodi su iz izvođenja opisanog u 5.3. ID-ovi se dodjeljuju redom implementacije i ne mijenjaju se.

### Jedinična ispitivanja backenda (CT)

| ID ispitnog slučaja | Scenarij ispitivanja | Ulazni podaci | Očekivani rezultat | Stvarni rezultat | Ishod | Koraci ispitivanja |
| --- | --- | --- | --- | --- | --- | --- |
| CT-01 | `ToPloviloDTO` prenosi sva polja plovila (F-002, F-004) | Plovilo sa svim poljima različitih vrijednosti, cijena 1234.56 | DTO ima iste vrijednosti u svim poljima | Kao očekivano | Prošlo | [`Mappers/PloviloMapperTests.cs`](../tests/backend/CharterBackend.UnitTests/Mappers/PloviloMapperTests.cs) |
| CT-02 | `ToLukaDTO` prenosi podatke luke (F-005) | Luka s koordinatama na 6 decimala | Naziv, mjesto i koordinate bez gubitka decimala | Kao očekivano | Prošlo | [`Mappers/LukaMapperTests.cs`](../tests/backend/CharterBackend.UnitTests/Mappers/LukaMapperTests.cs) |
| CT-03 | JWT sadrži podatke korisnika (NF-02) | Korisnik ID 7, uloga ADMINISTRATOR | Nakon provjere tokena: ID, e-pošta, uloga i Google identifikator | Kao očekivano | Prošlo | [`Services/AuthTokenProcessorTests.cs`](../tests/backend/CharterBackend.UnitTests/Services/AuthTokenProcessorTests.cs) |
| CT-04 | Rok i potpis JWT-a (NF-02, NF-05) | Novi token; provjera ispravnim i drugim ključem | Istek ≈ 1 h; drugi ključ odbijen | Kao očekivano | Prošlo | isto |
| CT-05 | Zastavice kolačića `ACCESS_TOKEN` (NF-05) | Zahtjev preko HTTPS-a i preko HTTP-a | `HttpOnly`, `SameSite=Lax`, ispravan rok; `Secure` samo na HTTPS-u | Kao očekivano (2 slučaja) | Prošlo | isto |
| CT-06 | Prva prijava stvara klijenta (C-01, F-001, NF-06) | Google identitet koji ne postoji u bazi | Novi korisnik: uloga `KORISNIK`, aktivan; token izrađen za njega i zapisan u kolačić | Kao očekivano | Prošlo | [`Services/AccountServiceTests.cs`](../tests/backend/CharterBackend.UnitTests/Services/AccountServiceTests.cs) |
| CT-07 | Ponovna prijava (C-01, F-001) | Postojeći korisnik s ulogom SKIPER | Nema novog računa; uloga ostaje SKIPER | Kao očekivano | Prošlo | isto |
| CT-08 | Prepoznavanje po Google identifikatoru (C-01, NF-02) | Isti `sub`, nova e-pošta | Prijavljen postojeći račun, novi se ne stvara | Kao očekivano | Prošlo | isto |
| CT-09 | Neaktivni korisnik (F-001) | Postojeći korisnik, `aktivan = false` | Prijava odbijena; kolačić se ne zapisuje | Kao očekivano | Prošlo | isto |
| CT-10 | Nedostaju podaci iz Googlea (C-01) | Bez identiteta; bez `sub`; bez e-pošte | Prijava odbijena; korisnik se ne stvara | Kao očekivano (3 slučaja) | Prošlo | isto |
| CT-11 | Nedopuštena povratna adresa (NF-05) | `https://evil.example`, `https://charterly.site.evil.example`, `https://charterly.site@evil.example`, `http://charterly.site`, prazno | 400 | Kao očekivano (5 slučajeva) | Prošlo | [`Controllers/AuthControllerTests.cs`](../tests/backend/CharterBackend.UnitTests/Controllers/AuthControllerTests.cs) |
| CT-12 | Dopuštena povratna adresa (C-01) | `https://charterly.site`, `https://charterly.site/profile` | Pokreće se Google prijava s povratkom na našu rutu | Kao očekivano (2 slučaja) | Prošlo | isto |
| CT-13 | `/api/auth/me` (NF-02) | Prijavljen korisnik, uloga VODITELJ | 200 s e-poštom i ulogom | Kao očekivano | Prošlo | isto |
| CT-14 | Neuspjela prijava ne otkriva detalje (F-001, NF-05) | Google prijava uspjela, korisnik neaktivan | Korisnik odbijen bez 500 i bez detalja iznimke | 500, tijelo sadrži `System.Exception` i stack trace | Nije prošlo | isto (bez `Skip`) |
| CT-15 | Deaktivacija vlastitog računa (F-001) | Prijavljen korisnik ID 4; u bazi i korisnik ID 5 | 204; korisnik 4 neaktivan, 5 aktivan; kolačić obrisan | Kao očekivano | Prošlo | [`Controllers/UserControllerTests.cs`](../tests/backend/CharterBackend.UnitTests/Controllers/UserControllerTests.cs) |
| CT-16 | Administrator deaktivira korisnika (F-001) | Poziv metode za postojećeg korisnika | 204; samo traženi korisnik neaktivan | Kao očekivano | Prošlo | isto |
| CT-17 | Deaktivacija nepostojećeg korisnika (F-001) | ID 9999 | 404 | Kao očekivano | Prošlo | isto |
| CT-18 | Uloge u `[Authorize(Roles = …)]` postoje u bazi (F-001, NF-02) | Svi kontroleri (refleksija) | Svaka uloga je iz popisa u shemi | Kao očekivano | Prošlo | [`Controllers/AutorizacijaTests.cs`](../tests/backend/CharterBackend.UnitTests/Controllers/AutorizacijaTests.cs) |
| CT-19 | Zauzeti termin skriva plovilo (F-003, AS-02) | Termin `ZAHTJEV` / `POTVRDENA` / `NEDOSTUPAN TERMIN` preko traženog razdoblja | Plovilo nije u rezultatu; slobodno plovilo jest | Kao očekivano (3 slučaja) | Prošlo | [`Controllers/FilterControllerTests.cs`](../tests/backend/CharterBackend.UnitTests/Controllers/FilterControllerTests.cs) |
| CT-20 | Otkazani termin ne skriva plovilo (F-003, AS-02) | Plovilo 1: `OTKAZANA`, plovilo 2: `POTVRDENA`, oba preko razdoblja | Plovilo 1 u rezultatu, plovilo 2 nije | Ni jedno plovilo u rezultatu | Nije prošlo | isto (bez `Skip`) |
| CT-21 | Granice razdoblja `[od, do)` (F-008, AS-03) | 8 položaja termina: dodiruje početak, dodiruje kraj, prije, poslije, prelazi početak, prelazi kraj, unutar, obuhvaća | Dodirni i nepreklapajući ne skrivaju plovilo; preklapajući skrivaju | Kao očekivano (8 slučajeva) | Prošlo | isto |
| CT-22 | Povrat prije preuzimanja (F-007) | `timeFrom` 14. 7., `timeTo` 12. 7. | 400 | Kao očekivano | Prošlo | isto |
| CT-23 | Povrat jednak preuzimanju (F-007, AS-03) | `timeFrom` = `timeTo` | 400 | 200 | Nije prošlo | isto (bez `Skip`) |
| CT-24 | Plovila u luci (F-003, F-005) | Dvije luke, plovila 1 i 2 u luci 1, plovilo 3 u luci 2 | Za luku 1 točno plovila 1 i 2 | Kao očekivano | Prošlo | [`Controllers/LukaControllerTests.cs`](../tests/backend/CharterBackend.UnitTests/Controllers/LukaControllerTests.cs) |
| CT-25 | Plovila u nepostojećoj luci (F-005) | ID luke 9999 | 404 | `NullReferenceException` (u API-ju 500) | Nije prošlo | isto (bez `Skip`) |
| CT-26 | Broj dana najma (AS-03, AS-05) | Plovilo 350 €/dan; trajanje 1 h, točno 72 h, točno 7 × 24 h, 7 dana i 1 sat, od 00:00 prvog do 23:59:59 trećeg dana | 1, 3, 7, 8 i 3 dana × 350 € | Kao očekivano (5 slučajeva) | Prošlo | [`Services/ReservationServiceTests.cs`](../tests/backend/CharterBackend.UnitTests/Services/ReservationServiceTests.cs) |
| CT-27 | Oprema po danu najma, usluga jednokratno (AS-05) | 72 h, oprema 25 € × 2, usluga 200 € | 350 × 3 + 25 × 2 × 3 + 200 = 1400 € | Kao očekivano | Prošlo | isto |
| CT-28 | Provjera zahtjeva za izračun cijene (F-007) | Ispravan zahtjev; povrat prije preuzimanja; nepostojeće plovilo; ista oprema dvaput; oprema bez količine; oprema s količinom 0; nepostojeća oprema; nepostojeća usluga | Ispravan prihvaćen; ostali odbijeni s porukom | Kao očekivano (8 slučajeva) | Prošlo | isto |
| CT-29 | Izrada rezervacije (F-007, F-009, AS-05) | 72 h s opremom i uslugom; 72 h bez dodataka | Termin u statusu `ZAHTJEV`; spremljen iznos 1400 € odnosno 1050 €; vezani klijent i odabrani dodaci | Kao očekivano (2 slučaja) | Prošlo | isto |
| CT-30 | Odbijena izrada (F-007, F-008) | Prošlo vrijeme; 0 osoba; 6 osoba uz kapacitet 5; oprema s količinom 0; preklapanje s postojećim zahtjevom | Odbijeno s porukom; novi termin se ne sprema | Kao očekivano (5 slučajeva) | Prošlo | isto |
| CT-31 | Izmjena opreme (F-011, AS-05) | Rezervacija od 72 h sa SUP daskom × 2 i uslugom; izmjena na SUP dasku × 3 i pomoćni čamac × 1 | Spremljene nove količine; usluga ostaje; iznos 1625 € | Kao očekivano | Prošlo | isto |
| CT-32 | Izmjena samo u statusu `ZAHTJEV` (F-011, AS-07) | Rezervacija u statusu `POTVRDENA` / `OTKAZANA` / `ZAVRSENA`; promjena broja osoba | Odbijeno; broj osoba i status nepromijenjeni | Kao očekivano (3 slučaja) | Prošlo | isto |
| CT-33 | Otkazivanje (F-009, F-011, AS-07) | `ZAHTJEV` i `POTVRDENA` 10 dana prije početka; `ZAHTJEV` 12 h prije početka; već `OTKAZANA`; `ZAVRSENA`; tuđa rezervacija; nepostojeća rezervacija | 200 i status `OTKAZANA`; 400 bez promjene statusa; 404 bez promjene statusa | Kao očekivano (7 slučajeva) | Prošlo | isto |
| CT-34 | Mapiranje prognoze (F-006, C-02) | Odgovor vanjskog servisa za 2 dana; drugi dan ima nepostojeći kod vremena | Oba dana sa svim poljima (temperature, UV indeks, izlazak i zalazak sunca, oborine, vjetar); drugi dan s opisom „Nepoznat kod” | Kao očekivano | Prošlo | [`Services/WeatherServiceTests.cs`](../tests/backend/CharterBackend.UnitTests/Services/WeatherServiceTests.cs) |
| CT-35 | Priručna memorija prognoze (F-006, AS-12) | Dva ista upita; zatim upit s drugim završnim datumom | Vanjski servis pozvan jednom; drugi datum ga poziva ponovno | Kao očekivano | Prošlo | isto |
| CT-36 | Kvar vanjskog servisa (NF-04) | Odgovor 500; istek vremena; neispravan JSON | Bez iznimke; prognoza prazna (`null`) | Kao očekivano (3 slučaja) | Prošlo | isto |
| CT-37 | Nepotpun odgovor vanjskog servisa (NF-04, AS-08) | `null` u nizu UV indeksa; kraći niz najviših temperatura | Bez iznimke; prvi dan vraćen s ispravnim podacima | `null` u nizu: cijela prognoza odbačena; kraći niz: `ArgumentOutOfRangeException` | Nije prošlo | isto (bez `Skip`) |
| CT-38 | Razdoblje prognoze (F-006, AS-08) | Bez datuma; početak nakon kraja; kraj 16 dana unaprijed; početak 93 dana unatrag; 92 dana unatrag do 15 dana unaprijed | 400 bez poziva vanjskog servisa; za granice 200 | Kao očekivano (5 slučajeva) | Prošlo | [`Controllers/WeatherControllerTests.cs`](../tests/backend/CharterBackend.UnitTests/Controllers/WeatherControllerTests.cs) |
| CT-39 | Prognoza nije dostupna (NF-04) | Servis vraća praznu prognozu nakon kvara vanjskog servisa | 503 s porukom | 200 bez sadržaja (kroz API 204 bez tijela) | Nije prošlo | isto (bez `Skip`) |

### Ispitivanja baze podataka (DB)

Svi slučajevi su u [`Baza/BazaTests.cs`](../tests/backend/CharterBackend.IntegrationTests/Baza/BazaTests.cs). Datumi termina su u 2099., da se ne sudare sa seed podacima.

| ID ispitnog slučaja | Scenarij ispitivanja | Ulazni podaci | Očekivani rezultat | Stvarni rezultat | Ishod | Koraci ispitivanja |
| --- | --- | --- | --- | --- | --- | --- |
| DB-01 | Skripte se izvode na svježoj bazi (C-08) | Prazna baza → `1-…setup.sql` → `2-…values.sql` | Bez pogreške; luke i plovila postoje; proširenje `btree_gist` instalirano | Kao očekivano | Prošlo | `DB01_…` |
| DB-02 | Preklapanje istog plovila (F-008, F-018) | Postojeći 1.–4. 7., novi 3.–5. 7.; kombinacije `ZAHTJEV`, `POTVRDENA`, `NEDOSTUPAN TERMIN` | Drugi upis odbijen, `23P01` | Kao očekivano (4 slučaja) | Prošlo | `DB02_…` |
| DB-03 | Dodirni termini i drugo plovilo (F-008, AS-03) | 1.–4. 7., zatim 4.–6. 7. istog plovila; 1.–4. 7. drugog plovila | Oba upisa uspijevaju | Kao očekivano | Prošlo | `DB03_…` |
| DB-04 | Otkazani termin ne zauzima plovilo (AS-02) | `OTKAZANA` 1.–4. 7., zatim `ZAHTJEV` 2.–3. 7. | Upis uspijeva | Kao očekivano | Prošlo | `DB04_…` |
| DB-05 | Vraćanje otkazanog preko zauzetog (F-008, F-009) | `OTKAZANA` 1.–4. 7., `POTVRDENA` 2.–3. 7., zatim otkazani → `ZAHTJEV` | `UPDATE` odbijen, `23P01` | Kao očekivano | Prošlo | `DB05_…` |
| DB-06 | Jedan klijent po rezervaciji (AS-06, F-014) | Rezervacija; klijent 1, skiper, zatim klijent 2 | Klijent 1 i skiper prolaze; klijent 2 odbijen, `P0001` | Kao očekivano | Prošlo | `DB06_…` |
| DB-07 | Rezervacija nad terminom nedostupnosti (F-018, ADR-03) | Termin `NEDOSTUPAN TERMIN`, zatim zapis u `REZERVACIJA` | Odbijeno, `P0001` | Kao očekivano | Prošlo | `DB07_…` |
| DB-08 | Povrat nije nakon preuzimanja (F-007) | `vrijemeDo` = `vrijemeOd`; `vrijemeDo` < `vrijemeOd` | Odbijeno, `23514` | Kao očekivano (2 slučaja) | Prošlo | `DB08_…` |
| DB-09 | Istodobni zahtjevi (NF-03) | Dvije veze istodobno upisuju isti termin plovila 3 i potvrđuju transakciju | Točno jedan upis uspijeva, drugi dobije `23P01` | Kao očekivano | Prošlo | `DB09_…` |

### Ispitivanja API-ja (IT)

| ID ispitnog slučaja | Scenarij ispitivanja | Ulazni podaci | Očekivani rezultat | Stvarni rezultat | Ishod | Koraci ispitivanja |
| --- | --- | --- | --- | --- | --- | --- |
| IT-01 | EF model odgovara shemi (C-08) | Čitanje jednog retka svakog entiteta iz `AppDbContext`-a | Bez pogreške | Kao očekivano | Prošlo | [`Api/KatalogApiTests.cs`](../tests/backend/CharterBackend.IntegrationTests/Api/KatalogApiTests.cs) |
| IT-02 | Popis plovila i nazivi polja (F-002) | `GET /api/plovilo` | 200; sva plovila iz baze; polja koja čita frontend (`idplovila`, `nazivplovila`, `dnevnacijenanajma`, `idluke`…) | Kao očekivano | Prošlo | isto |
| IT-03 | Plovilo po ID-u (F-004) | `/api/plovilo/1`, `/999999`, `/abc` | 200; 404 „Plovilo nije pronađeno”; 404 | Kao očekivano (3 slučaja) | Prošlo | isto |
| IT-04 | Pretraga po nazivu (F-003) | `search?name=Morska Vla`; bez parametra; `name=qxzjwv` | Sadrži „Morska Vila”; 400; prazan popis | Kao očekivano | Prošlo | isto |
| IT-05 | Luke, vrste plovila, proizvođači, oprema i usluge (F-005, F-003, F-007) | `GET /api/luka`, `/api/luka/1`, `/api/luka/999999`, `/api/plovilo/tipplovila`, `/api/plovilo/proizvodac`, `/api/oprema`, `/api/usluge` | Svi zapisi iz baze s poljima koja čita frontend; 404 „Luka nije pronađena” | Kao očekivano | Prošlo | isto |
| IT-06 | Filtar s tijelom s frontenda (F-003) | Tijelo kakvo šalje `Details.jsx` (camelCase: cijena, vrste, luke) i `Map.jsx` (PascalCase: kapacitet, kabine, ležajevi, luke) | Ista plovila kao izravan SQL upit s istim uvjetima | Kao očekivano (2 slučaja) | Prošlo | [`Api/FilterApiTests.cs`](../tests/backend/CharterBackend.IntegrationTests/Api/FilterApiTests.cs) |
| IT-07 | Filtar po razdoblju nad pravom bazom (F-003, F-008, AS-02) | Plovilo 1 `ZAHTJEV` preko razdoblja; plovilo 2 završava točno na početku; razdoblje bez oznake zone | Plovilo 1 skriveno, plovilo 2 prikazano | Kao očekivano | Prošlo | isto |
| IT-08 | Datum s oznakom UTC (AS-03) | `timeFrom`/`timeTo` u obliku `2099-07-05T10:00:00Z` | Definirano ponašanje, ne 500 | 500 (Npgsql odbija `DateTime` s `Kind=Utc` za `timestamp without time zone`) | Nije prošlo | isto (bez `Skip`) |
| IT-09 | `/api/auth/me` i valjanost tokena (NF-02, NF-05) | Bez kolačića; valjan token; drugi ključ; istekao token; nasumičan niz | 401; 200 s `mail` i `uloga`; 401; 401; 401 | Kao očekivano (5 slučajeva) | Prošlo | [`Api/AutentifikacijaApiTests.cs`](../tests/backend/CharterBackend.IntegrationTests/Api/AutentifikacijaApiTests.cs) |
| IT-10 | Deaktivirani korisnik (F-001) | Neaktivan korisnik s valjanim tokenom; aktivan korisnik koji pozove `DELETE /api/user/me` | 401; 204, a isti token zatim 401 | Kao očekivano | Prošlo | isto |
| IT-11 | Ovlasti za deaktivaciju drugog korisnika (F-001, NF-02) | `DELETE /api/user/{id}` bez prijave i s ulogom KORISNIK, VODITELJ, ADMINISTRATOR | 401; 403; 403; 204 | Kao očekivano (4 slučaja) | Prošlo | isto |
| IT-12 | Pokretanje Google prijave (C-01, NF-05) | `returnUrl=https://evil.example`; `returnUrl=https://charterly.site` | 400; 302 na `accounts.google.com` s `client_id`, `redirect_uri`, `state` i `prompt=select_account` | Kao očekivano | Prošlo | isto |
| IT-13 | Pristup rutama rezervacija (NF-02, F-007, F-010, F-011) | Izrada, izračun cijene, popis, dohvat, izmjena i otkazivanje, bez prijave i s ulogom ADMINISTRATOR | 401; 403 | Kao očekivano (6 slučajeva) | Prošlo | [`Api/RezervacijeApiTests.cs`](../tests/backend/CharterBackend.IntegrationTests/Api/RezervacijeApiTests.cs) |
| IT-14 | Izrada, popis i dohvat rezervacije (F-007, F-010, AS-05) | Plovilo 3, 3 dana, oprema 1 × 2, usluga 1 | Izračunana i spremljena cijena jednake su dnevna cijena × 3 + oprema × 2 × 3 + usluga (cijene iz baze); status `ZAHTJEV`; polja koja čita stranica „Moje rezervacije”; dohvat po ID-u vraća istu rezervaciju | Kao očekivano | Prošlo | isto |
| IT-15 | Izmjena i otkazivanje tuđe rezervacije (F-011, NF-02) | Klijent B mijenja i otkazuje rezervaciju klijenta A | 400; 404; rezervacija klijenta A nepromijenjena | Kao očekivano | Prošlo | isto |
| IT-16 | Dohvat tuđe i nepostojeće rezervacije (F-010) | Klijent B dohvaća rezervaciju klijenta A; ID 999999 | 404; 404 | 400; 400 | Nije prošlo | isto (bez `Skip`) |

### Jedinična ispitivanja komponenti frontenda (FE)

| ID ispitnog slučaja | Scenarij ispitivanja | Ulazni podaci | Očekivani rezultat | Stvarni rezultat | Ishod | Koraci ispitivanja |
| --- | --- | --- | --- | --- | --- | --- |
| FE-01 | `BoatCard` prikazuje podatke plovila (F-002) | Plovilo Morska Vila, luka ACI marina Split | Naziv, naziv luke, cijena s „€”, gumb „Rezerviraj” | Kao očekivano | Prošlo | [`components/BoatCard.test.jsx`](../frontend/src/components/BoatCard.test.jsx) |
| FE-02 | Model `Vessel` iz odgovora API-ja (F-002) | Odgovor `GET /api/plovilo/{id}` sa svim poljima različitih vrijednosti | Svojstva `id`, `name`, `capacity`, `rooms`, `beds`… s istim vrijednostima | Kao očekivano | Prošlo | [`models/Vessel.test.js`](../frontend/src/models/Vessel.test.js) |
| FE-03 | Klizač: vrijednost izvan raspona (F-003) | Klizač 0–100 s vrijednostima −50 i 500; prazan unos (NaN) | Ispuna klizača ostaje unutar klizača | Kao očekivano (2 slučaja) | Prošlo | [`components/RangeSlider.test.jsx`](../frontend/src/components/RangeSlider.test.jsx) |
| FE-04 | Klizač: ručica preko druge (F-003) | Ručice 20 i 60; donja pomaknuta na 80, gornja na 10 | `onChange(60, 80)`, zatim `onChange(10, 20)` | Kao očekivano | Prošlo | isto |
| FE-05 | Odabir više opcija (F-003) | Označene Jedrilica i Gulet, zatim odznačena Jedrilica | Javljeni popis `['Gulet']` | Kao očekivano | Prošlo | [`components/CheckboxGroup.test.jsx`](../frontend/src/components/CheckboxGroup.test.jsx) |
| FE-06 | Kartica plovila na karti (F-002, F-005) | Plovilo uz `viewButton` i bez njega | Podaci plovila; poveznica „Pregledaj” na `/vessel/1` samo uz `viewButton` | Kao očekivano | Prošlo | [`components/Cards.test.jsx`](../frontend/src/components/Cards.test.jsx) |
| FE-07 | Otvaranje stranice plovila (F-004) | Klik na „Rezerviraj” | Otvorena ruta `/vessel/:id` | Kao očekivano | Prošlo | [`components/BoatCard.test.jsx`](../frontend/src/components/BoatCard.test.jsx) |
| FE-08 | Zaglavlje za neprijavljenog korisnika (C-01) | `/api/auth/me` vraća 401 | Poveznica „Prijava” na `/login`, logo vodi na početnu, nema „Odjava”; stranica se ne ruši | Kao očekivano | Prošlo | [`components/Header.test.jsx`](../frontend/src/components/Header.test.jsx) |
| FE-09 | Zaglavlje za prijavljenog korisnika i odjava (C-01) | `/api/auth/me` vraća korisnika; klik na „Odjava” | E-pošta s poveznicom na profil; poslan `POST /api/auth/logout`; zatim ponovno „Prijava” | Kao očekivano | Prošlo | isto |
| FE-10 | Profil korisnika (F-001) | Prijavljen voditelj | Prikazane e-pošta i uloga | Kao očekivano | Prošlo | [`views/Profile.test.jsx`](../frontend/src/views/Profile.test.jsx) |
| FE-11 | Početna stranica (F-002) | Četiri plovila u dvije luke | Naslov „Unajmite jedno od 4 plovila danas!”; točno 3 kartice s nazivima luka | Kao očekivano | Prošlo | [`views/Home.test.jsx`](../frontend/src/views/Home.test.jsx) |
| FE-12 | Početna stranica kad API ne uspije (NF-04) | `/api/plovilo` vraća 500 | Naslov bez izmišljenog broja plovila | Naslov glasi „Unajmite jedno od 999 plovila danas!” | Nije prošlo | isto (bez `test.skip`) |
| FE-13 | Katalog plovila (F-002, F-003) | Dva plovila (1200 € i 3450 €) u dvije luke | Obje kartice s nazivima luka; raspon cijene 0 – 3500 | Kao očekivano | Prošlo | [`views/Details.test.jsx`](../frontend/src/views/Details.test.jsx) |
| FE-14 | Filtar u katalogu (F-003) | Najniža cijena 500, vrsta Jedrilica, luka Marina Zadar; zatim „Poništi” | Poslano `{ priceLower: 500, priceHigher: 3500, vesselTypes: ["Jedrilica"], harborIds: [2] }`; prikazan rezultat filtra; nakon „Poništi” početne vrijednosti i sva plovila | Kao očekivano | Prošlo | isto |
| FE-15 | Stranica plovila (F-004) | `/vessel/1` | Naziv, model i godina, cijena po danu, kapacitet, ležajevi, kabine; naslov kartice „Morska Vila \| Charterly” | Kao očekivano | Prošlo | [`views/Vessel.test.jsx`](../frontend/src/views/Vessel.test.jsx) |
| FE-16 | Nepostojeće plovilo (F-004, NF-04) | `/vessel/999999`; API vraća 404 „Plovilo nije pronađeno” | Poruka da plovilo ne postoji | Stranica trajno prikazuje „Loading data.....” | Nije prošlo | isto (bez `test.skip`) |

## 5.3 Provedena ispitivanja i rezultati

<!-- **Najnovije izvođenje u kontinuiranoj integraciji:** [poveznica na izvođenje workflowa CI na GitHubu], revizija `[kratki hash commita]`. -->

**Lokalna izvođenja:**

| Izvođenje | Datum i revizija aplikacije | Okruženje | Rezultat | Dokaz |
| --- | --- | --- | --- | --- |
| CT-01 – CT-25 | 7. 12. 2026. | Arch Linux, .NET SDK 10.0.114 | 37 slučajeva prošlo, 5 preskočenih. Preskočeni slučajevi izvedeni bez `Skip`: CT-14, CT-18, CT-20, CT-23 i CT-25 nisu prošli (5.2) | `dotnet test --project tests/backend/CharterBackend.UnitTests/CharterBackend.UnitTests.csproj` |
| DB-01 – DB-09, IT-01 – IT-12 | 7. 12. 2026. | Arch Linux, .NET SDK 10.0.114 | 32 slučaja prošla, 3 preskočena. Preskočeni slučajevi izvedeni bez `Skip`: IT-01, IT-08 i slučaj ADMINISTRATOR u IT-11 nisu prošli (5.2) | `dotnet test --solution backend/CharterBackend.slnx` |
| FE-01 – FE-16 | 8. 12. 2026. | Arch Linux, Node.js 26, Vitest 5 | 15 slučajeva prošlo, 2 preskočena. Preskočeni slučajevi izvedeni bez `test.skip`: FE-12 i FE-16 nisu prošli (5.2) | `cd frontend && npm test` |
| CT-01 – CT-39 | 16. 12. 2026. | Arch Linux, .NET SDK 10.0.114 | 80 slučajeva prošlo, 6 preskočenih. Preskočeni slučajevi izvedeni bez `Skip`: CT-14, CT-20, CT-23, CT-25, CT-37 i CT-39 nisu prošli (5.2) | `dotnet test --project tests/backend/CharterBackend.UnitTests/CharterBackend.UnitTests.csproj` |
| DB-01 – DB-09, IT-01 – IT-16 | 16. 12. 2026. | Arch Linux, .NET SDK 10.0.114 | 42 slučaja prošla, 2 preskočena. Preskočeni slučajevi izvedeni bez `Skip`: IT-08 i IT-16 nisu prošli (5.2) | `dotnet test --project tests/backend/CharterBackend.IntegrationTests/CharterBackend.IntegrationTests.csproj` |
| FE-01 – FE-16 | 16. 12. 2026. | Arch Linux, Node.js 26, Vitest 5 | 15 slučajeva prošlo, 2 preskočena (FE-12, FE-16), kao 8. 12. | `cd frontend && npm test` |



## 5.4 Poznati nedostaci i ograničenja ispitivanja

**Nedostaci otkriveni ispitivanjem:**

| Problem ili ograničenje | Korisniku vidljiv učinak ili neprovjereno ponašanje | Dokaz ili poveznica na zadatak |
| --- | --- | --- |
| Otkazana rezervacija i dalje skriva plovilo iz pretrage | Plovilo slobodno nakon otkazivanja ne pojavljuje se u pretrazi po razdoblju | CT-20 |
| Neuspjela prijava vraća 500 sa stack traceom | Neaktivni korisnik dobije pogrešku poslužitelja; odgovor otkriva interne detalje koda | CT-14 |
| Filtar s datumom u UTC obliku vraća 500 | Pretraga po razdoblju pada ako frontend pošalje datum iz `toISOString()` | IT-08 |
| Plovila u nepostojećoj luci vraćaju 500 | Pogreška poslužitelja umjesto „Luka nije pronađena” | CT-25 |
| Filtar prihvaća razdoblje u kojem je povrat jednak preuzimanju | Prazno razdoblje vraća sva plovila umjesto poruke | CT-23 |
| Početna stranica prikazuje izmišljeni broj plovila | Dok se plovila učitavaju i kad API ne radi, naslov tvrdi „Unajmite jedno od 999 plovila” | FE-12 |
| Stranica nepostojećeg plovila trajno se učitava | Za nepostojeći ID korisnik zauvijek vidi „Loading data.....” umjesto poruke | FE-16 |
| Dohvat tuđe ili nepostojeće rezervacije vraća 400 | Odgovor ne razlikuje nepostojeću rezervaciju od neispravnog zahtjeva | IT-16 |
| Kad vanjski meteorološki servis ne radi, prognoza vraća 204 bez tijela | Stranica plovila prazan odgovor čita kao JSON i prikazuje tehničku poruku o grešci umjesto obavijesti da prognoza nije dostupna | CT-39 |
| Nepotpun odgovor meteorološkog servisa | Ako servis za jedan dan ne vrati jednu vrijednost, ne prikazuje se prognoza ni za jedan dan; nizovi različitih duljina daju 500 | CT-37 |

**Ograničenja ispitivanja:**

| Problem ili ograničenje | Korisniku vidljiv učinak ili neprovjereno ponašanje | Dokaz ili poveznica na zadatak |
| --- | --- | ---|
| Statička provjera koda (lint) nije dio kontinuirane integracije | Postojeći kod ima 9 neispravljenih grešaka lint-a (neiskorišteni uvozi i varijable), pa bi uključena provjera rušila svako izvođenje | `.github/workflows/ci.yml` |
| Stvarna Google prijava nije automatski ispitana | Ispitana je konfiguracija preusmjeravanja (IT-12) i obrada rezultata prijave (CT-06 – CT-10), ali ne i povratak s Googleove stranice | Ručna provjera planirana |
| Jedinična ispitivanja koriste EF InMemory | InMemory ne provodi UNIQUE, CHECK, okidače ni `EXCLUDE`. Za ta pravila mjerodavna su DB ispitivanja | — |
| Karta luka (`Map.jsx`) nije ispitana | Leaflet karta ne može se iscrtati u simuliranom pregledniku; prikaz luka i plovila na karti nije automatski provjeren | Planirano u sustavskim ispitivanjima |
| Sustavska (E2E) i nefunkcijska ispitivanja nisu provedena | Cijeli tijekovi u pravom pregledniku, responzivnost, pristupačnost i performanse nisu automatski provjereni | Planirano |
| Frontend rezervacija i prognoze nije ispitan | Odabir razdoblja, opreme i usluga u `ReservationModal.jsx`, stranica „Moje rezervacije” i prikaz prognoze na stranici plovila nisu automatski provjereni; backend tih funkcionalnosti jest (CT-26 – CT-39, IT-13 – IT-16) | Planirano |
