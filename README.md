# WindGuard – vėjo parkų ir gedimų valdymo sistema

KTU Saityno taikomųjų programų projektavimas. 1 laboratorinis darbas – REST API.

## Technologijos

- C# / ASP.NET Core 10, EF Core 10, MySQL 8.4, OpenAPI / Swagger UI, Postman.
- Ateityje: JWT ir rolės (L2), React + TypeScript ir Azure (L3).

## Paleidimas (Windows 11)

Reikia .NET 10 SDK, Docker Desktop ir Postman. PowerShell iš šakninio katalogo:

```powershell
docker compose up -d --wait
dotnet restore backend/WindGuard.Api/WindGuard.Api.csproj
dotnet build backend/WindGuard.Api/WindGuard.Api.csproj
dotnet run --project backend/WindGuard.Api/WindGuard.Api.csproj --launch-profile http
```

API: http://localhost:5070/api/parks
Swagger UI: http://localhost:5070/docs
OpenAPI JSON: http://localhost:5070/swagger/v1/swagger.json

Development aplinkoje duomenų bazės schema kuriama automatiškai su EnsureCreatedAsync ir tik tuščiai DB įterpiami 5 parkai, 10 jėgainių ir 20 gedimų. Produkcijai reikės EF migracijų.

MySQL Workbench: host 127.0.0.1, port 3307, user windguard, password windguard_local_only, schema windguard. Tai **tik vietinio demonstravimo** prisijungimas, kurio negalima naudoti Azure. Produkcijoje prisijungimo duomenys perduodami per ConnectionStrings__WindGuard aplinkos kintamąjį.

## API – 3 esybės, 15 privalomų metodų

WindPark (1) → (N) WindTurbine (1) → (N) FaultReport.

| Metodai | Kelias |
|---|---|
| GET/POST | /api/parks |
| GET/PUT/DELETE | /api/parks/{parkId} |
| GET/POST | /api/parks/{parkId}/turbines |
| GET/PUT/DELETE | /api/parks/{parkId}/turbines/{turbineId} |
| GET/POST | /api/parks/{parkId}/turbines/{turbineId}/faults |
| GET/PUT/DELETE | /api/parks/{parkId}/turbines/{turbineId}/faults/{faultId} |

Papildomas GET /api/parks/{parkId}/summary sukonstruoja suvestinę iš kelių esybių.

Visų sąrašų GET metodai priima page, pageSize (1–100) ir filtrus: search, status, faults taip pat priority. JSON atsakymuose yra hypermedia nuorodos (links).

HTTP atsakų kodai: 200, 201, 204, 400, 404, 409. Negalima šalinti parko, kol jame yra jėgainių; negalima šalinti jėgainės, kol ji turi gedimų.

## Postman demonstracija

Importuokite postman/WindGuard-L1.postman_collection.json. Paleiskite 01 — Privalomi 15 metodų (Run folder). Testai sukuria parką, jėgainę, gedimą, peržiūri, pakeičia ir pašalina įrašus tinkama tvarka. Sukurtų objektų ID perduodami automatiškai.

02 — Papildomi ir klaidų testai tikrina 400, 404, 409 bei suvestinę.

## Kodo struktūra

- backend/WindGuard.Api/Program.cs – paslaugų konfigūracija, OpenAPI ir DB inicializavimas.
- Controllers – 3 valdikliai su CRUD ir sąrašo gavimu.
- Domain – trys hierarchinės esybės.
- Contracts – užklausų validacija, atsakymo DTO ir puslapiavimas.
- Data – DbContext ir prasmingų testinių duomenų užpildymas.
- .github/workflows/backend-build.yml – automatinis kompiliavimo patikrinimas.

L2 metu bus pridėta naudotojų registracija, JWT, refresh token ir 3 rolės. L3 metu React/TypeScript naudotojo sąsaja naudos šį REST API. Kol kas autentifikacija nepridėta, nes tai antrojo laboratorinio užduotis.
