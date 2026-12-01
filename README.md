# WindGuard – vėjo jėgainių parkų ir gedimų valdymo sistema

**1 ir 2 laboratoriniai darbai.** ASP.NET Core 10 + EF Core + MySQL + OpenAPI + JWT (3 rolės, refresh token, logout). Trečiajame laboratoriniame bus React + TypeScript frontend.

## Paleidimas Windows / PowerShell

Reikia .NET 10 SDK, Docker Desktop, Postman.

```powershell
docker compose up -d --wait
```

**JWT slapto rakto ir administratoriaus slaptažodžio į Git nekelkite.** Vykdykite projekto šakniniame kataloge:

```powershell
$p = "backend/WindGuard.Api/WindGuard.Api.csproj"
$key = [Convert]::ToBase64String([System.Security.Cryptography.RandomNumberGenerator]::GetBytes(48))
dotnet user-secrets set "Jwt:SigningKey" "$key" --project $p
dotnet user-secrets set "BootstrapAdmin:Email" "admin@windguard.local" --project $p
dotnet user-secrets set "BootstrapAdmin:Password" "PAKEISKITE_SAVO_ILGU_UNIKALIU_SLAPTAZODZIU" --project $p
```

Pavyzdinį slaptažodį **pakeiskite savo** (ne trumpesniu nei 12 simbolių). Admin paskyra automatiškai sukuriama tik jeigu tokios rolės naudotojo dar nėra.

```powershell
dotnet restore backend/WindGuard.Api/WindGuard.Api.csproj
dotnet build backend/WindGuard.Api/WindGuard.Api.csproj
dotnet run --project backend/WindGuard.Api/WindGuard.Api.csproj --launch-profile http
```

- Swagger: http://localhost:5070/docs
- OpenAPI: http://localhost:5070/swagger/v1/swagger.json
- API: http://localhost:5070/api/parks (be JWT nuo L2 teisingai grąžina 401)

**MySQL**: vietinis Docker konteineris 3307 prievade (arba jūsų anksčiau pakeistame 3308). Prievado numeris turi sutapti tarp docker-compose.yml ir backend/WindGuard.Api/appsettings.Development.json. Jei MySQL duomenų tomas jau sukurtas, jo slaptažodis nepasikeis vien pakeitus compose failą. **Nevykdykite docker compose down -v**, jeigu reikia išsaugoti duomenis.

## 1 laboratorinis – REST API

Hierarchija: Parkas (1:N) Jėgainė (1:N) Gedimas. Visiems trims objektams: CREATE, READ, UPDATE, DELETE, LIST – iš viso 15 metodų. Yra puslapiavimas, filtravimas, hypermedia, suvestinė ir teisingi HTTP statuso kodai.

## 2 laboratorinis – JWT ir rolės

| HTTP | API adresas | Paskirtis |
|---|---|---|
| POST | /api/auth/register | Registracija. Naujas naudotojas visada technician. |
| POST | /api/auth/login | Pasirašyto JWT ir refresh token gavimas. |
| POST | /api/auth/refresh | Rotate refresh token, grąžina naują porą. |
| POST | /api/auth/logout | Atšaukia visus naudotojo žetonus. |
| GET | /api/auth/me | Prisijungusio naudotojo duomenys. |
| GET | /api/users | Tik administratorius. |
| PUT | /api/users/{userId}/role | Administratorius keičia rolę. |
| GET, POST | /api/parks/{parkId}/members | Administratorius priskiria naudotojus. |
| DELETE | /api/parks/{parkId}/members/{userId} | Administratorius panaikina prieigą. |
| PUT | /api/parks/{parkId}/turbines/{turbineId}/faults/{faultId}/assignment | Valdytojas paskiria techniką. |

**Rolės**: administrator (visa sistema), manager (priskirti parkai), technician (priskirti parkai ir tik jam priskirtų gedimų keitimas). Prisiregistravęs naudotojas automatiškai negauna jokio parko teisių.

JWT turi sub (naudotojo ID), role, ver (sesijos atšaukimo versija), jti. Access token galioja 15 min., refresh – 7 dienas. Refresh token saugomas MySQL tik SHA-256 maišos pavidalu, po panaudojimo senasis atšaukiamas. Logout panaikina žetonų galiojimą, įskaitant dar nepasibaigusį access token.

**Postman:** importuokite postman/WindGuard-L1.postman_collection.json. Kolekcijos kintamuosiuose užpildykite adminEmail, adminPassword ir testPassword (bent 12 simbolių). Paleiskite aplanką 00 – L2 JWT + rolės; po to galima tikrinti L1 15 metodų.

**Klaidos:** 401 – neteisingas/nepateiktas JWT, 403 – neturima teisė į konkretų parką ar veiksmą. Papildomi testai scripts/auth-test.sh; GitHub Actions atlieka bandymus su MySQL.

## Duomenų bazės suderinamumas

Senoji L1 DB buvo kuriama per EF EnsureCreated. L2 nešalindamas jau esančių parkų, jėgainių ar gedimų įrašų prideda users, park_memberships, refresh_tokens ir fault_assignments lenteles su CREATE TABLE IF NOT EXISTS. Tai laboratorinio atnaujinimo strategija; ateityje ją reikia pakeisti EF Core migracijomis ir atsarginėmis kopijomis.

## Azure diegimas

Žr. [Azure diegimo instrukciją](infra/azure/README.md). Rankinis GitHub Actions deploy workflow tik publikuoja į jau sukurtą Azure App Service; **nemokamų ar mokamų debesijos išteklių jis pats nekuria**. Secrets laikomi Azure App Service nustatymuose, o ne Git.

## Kodo struktūra

- backend/WindGuard.Api/Auth/ – JWT generavimas, teisių tikrinimas.
- backend/WindGuard.Api/Controllers/ – REST, prisijungimas, naudotojai.
- backend/WindGuard.Api/Data/ – EF Core, testinių duomenų įrašymas, L2 schema.
- backend/WindGuard.Api/Domain/ – esybės ir rolės.
- postman/ – L1 + L2 demonstracija.
- scripts/ – integraciniai tikrinimai.
- .github/workflows/ – CI ir pasirenkamas Azure publikavimas.

Šioje versijoje frontend dar nėra; jis bus kuriamas 3 laboratorinio metu.


## 3 laboratorinis – React + TypeScript naudotojo sąsaja

Frontend yra kataloge [frontend/](frontend/), pilnos instrukcijos – [frontend/README.md](frontend/README.md).
Prijunkite veikiančią L2 API ir antrame PowerShell lange vykdykite:

```powershell
cd frontend
npm install
npm run dev
```

Svetainė: **http://localhost:5173**. Vite persiunčia `/api` užklausas į `http://localhost:5070`.

UI realizuota registracija, prisijungimas, JWT atnaujinimas ir atsijungimas; trijų esybių CRUD formos,
filtravimas, puslapiavimas, administratoriaus rolės/parkų teisių valdymas ir gedimų priskyrimas technikui.
Naudojamas responsive dizainas, mobilus hamburgeris, originali SVG iliustracija, vektorinės ikonėlės,
nestandartiniai šriftai, modalai, animacijos ir toast pranešimai.

**Wireframe** prototipai: [apžvalga](docs/wireframes/01-dashboard.svg),
[parkai](docs/wireframes/02-parks.svg),
[gedimo forma](docs/wireframes/03-fault-modal.svg).
Frontend testavimui GitHub Actions vykdo `npm run build`.

**Debesija:** paruošta Azure Static Web Apps SPA konfigūracija, bet pats frontend ir backend dar
nėra publikuoti Azure; tam reikia Azure išteklių ir tinkamai sukonfigūruotų CORS/API URL.
