# WindGuard – vėjo jėgainių parkų ir gedimų valdymo sistema

[Atidaryti svetainę](https://stwindguardstudent.z1.web.core.windows.net/) · [Patikrinti API būseną](https://app-windguard-api-cafkd4ctdvfgczgu.swedencentral-01.azurewebsites.net/health)

**T120B165 · Saityno taikomųjų programų projektavimas · L1–L3**

## Projekto uždavinys

Kai gedimai registruojami atskiruose failuose ir žinutėse, parko valdytojui sunku nustatyti, kurią jėgainę reikia tikrinti pirmiausia ir kas už ją atsakingas. „WindGuard“ vienoje vietoje susieja parkus, jėgaines, gedimų pranešimus ir atsakingus technikus.

Pavyzdžiui, technikas pastebi, kad kaista generatorius. Pasirinkęs parką ir jėgainę, jis aprašo požymius bei nurodo prioritetą. Valdytojas gali paskirti darbą kitam to paties parko technikui. Atsakingas technikas atnaujina gedimo būseną, o valdytojas suvestinėje mato, kiek aktyvių ir kritinių gedimų dar liko.

Sistema remiasi naudotojų įvestais duomenimis. Ji nerenka telemetrijos ir nuotoliniu būdu nevaldo jėgainių.

## Naudotojai ir teisės

| Vaidmuo | Ką gali atlikti |
| --- | --- |
| Technikas (`technician`) | Matyti priskirtų parkų duomenis, registruoti gedimus ir redaguoti tik jam paskirtus gedimus. Jo užregistruotas gedimas automatiškai priskiriamas jam. |
| Parko valdytojas (`manager`) | Redaguoti priskirtus parkus, įtraukti ir atnaujinti jėgaines, tvarkyti gedimus ir skirti užduotis parko technikams. |
| Administratorius (`administrator`) | Valdyti visus parkus, jėgaines ir gedimus, keisti naudotojų vaidmenis bei narystes. Tik administratorius gali sukurti ar pašalinti parką ir pašalinti jėgainę. |

**Po registracijos parkų sąrašas tuščias?** Nauja paskyra gauna techniko vaidmenį. Administratorius turi priskirti naudotoją bent vienam parkui. Pakeitus vaidmenį reikia prisijungti iš naujo.

## Sistemos architektūra ir diegimas

```mermaid
flowchart LR
    subgraph client["Naudotojo įrenginys"]
        browser["Interneto naršyklė"]
    end
    subgraph azure["Microsoft Azure"]
        web["Azure Blob Storage<br/>HTML, CSS ir JavaScript"]
        api["Azure App Service<br/>ASP.NET Core 10 · WindGuard.Api.dll"]
        db[("MySQL<br/>WindGuard DB")]
    end
    browser <-->|HTTPS| web
    browser <-->|HTTPS / JSON| api
    api <-->|SQL / TLS| db
```

Naršyklė atsisiunčia „React“ programą iš „Azure Blob Storage“. Prisijungimo ir duomenų užklausas ji siunčia tiesiai į „Azure App Service“. API tikrina naudotojo teises ir per „Entity Framework Core“ kreipiasi į „MySQL“. Naršyklė tiesioginės prieigos prie duomenų bazės neturi.

| Dalis | Technologijos ir kodas |
| --- | --- |
| Naudotojo sąsaja | [React 19, TypeScript, Vite](frontend/), „React Router“, „Lucide“ SVG piktogramos |
| REST API | [ASP.NET Core 10 kontroleriai](backend/WindGuard.Api/Controllers/), [užklausų ir atsakymų modeliai](backend/WindGuard.Api/Contracts/) |
| Prieigos valdymas | [JWT išdavimas](backend/WindGuard.Api/Auth/TokenService.cs), [parkų ir gedimų prieigos taisyklės](backend/WindGuard.Api/Auth/ParkAccessService.cs) |
| Duomenys | [EF Core duomenų modelis](backend/WindGuard.Api/Data/WindGuardDbContext.cs), [demonstraciniai įrašai](backend/WindGuard.Api/Data/DemoSeeder.cs) |

## Vietinis paleidimas

Reikia .NET 10 SDK, „Docker Desktop“ su „Docker Compose“, „Node.js“ 22 su npm ir „PowerShell“ 7.1 arba naujesnės versijos. Naudokite du terminalus. Abu atverkite projekto šakniniame aplanke, kuriame yra [docker-compose.yml](docker-compose.yml).

### 1. Paleiskite „MySQL“ pirmame terminale

Įjunkite „Docker Desktop“ ir vykdykite

```powershell
docker compose up -d --wait
docker compose ps
```

Konteineryje veikia „MySQL“ 8.4. Vietinė API jungiasi per `127.0.0.1:3308`, konteinerio viduje naudojamas `3306` prievadas. Pakeitę prievadą, suderinkite jį su [kūrimo aplinkos konfigūracija](backend/WindGuard.Api/appsettings.Development.json).

### 2. Pirmą kartą nustatykite vietines paslaptis

Jei jau turite veikiantį JWT raktą ir administratorių, pereikite prie 3 žingsnio. Naujoje aplinkoje naudokite atskirą vietinį slaptažodį. Šios komandos sugeneruoja atsitiktinį pasirašymo raktą ir išsaugo nustatymus per `dotnet user-secrets`.

```powershell
$project = "backend/WindGuard.Api/WindGuard.Api.csproj"
$key = [Convert]::ToBase64String([System.Security.Cryptography.RandomNumberGenerator]::GetBytes(48))
$password = Read-Host "Vietinio administratoriaus slaptažodis (bent 12 simbolių)" -MaskInput
if ($password.Length -lt 12) { throw "Slaptažodis per trumpas." }
dotnet user-secrets set "Jwt:SigningKey" $key --project $project
dotnet user-secrets set "BootstrapAdmin:Email" "admin@windguard.local" --project $project
dotnet user-secrets set "BootstrapAdmin:Password" $password --project $project
Remove-Variable key, password
```

Administratoriaus paskyra sukuriama tik tada, kai duomenų bazėje dar nėra administratoriaus. Pakeitus `BootstrapAdmin:Password` esamos paskyros slaptažodis nepasikeis. Nekelkite raktų, slaptažodžių ar žetonų į „Git“.

### 3. Paleiskite API pirmame terminale

```powershell
dotnet run --project backend/WindGuard.Api/WindGuard.Api.csproj --launch-profile http
```

Kūrimo aplinkoje API paleidimo metu paruošia duomenų bazę. Jei parkų lentelė tuščia, įrašomi demonstraciniai duomenys.

| Adresas | Laukiamas rezultatas |
| --- | --- |
| [API būsena](http://localhost:5070/health) | `200` ir `{"status":"healthy"}`, kai API gali prisijungti prie duomenų bazės |
| [Swagger UI](http://localhost:5070/docs) | Interaktyvi dokumentacija kūrimo aplinkoje |
| [OpenAPI JSON](http://localhost:5070/swagger/v1/swagger.json) | Pagal kodą sugeneruotas API aprašas |
| [Parkų sąrašas](http://localhost:5070/api/parks) | Be galiojančio žetono grąžinamas `401` |

### 4. Paleiskite sąsają antrame terminale

```powershell
Set-Location frontend
npm ci
npm run dev
```

Atidarykite [http://127.0.0.1:5173](http://127.0.0.1:5173) ir prisijunkite vietinio administratoriaus duomenimis. Vietiniams bandymams `VITE_API_BASE_URL` palikite tuščią. [„Vite“ konfigūracija](frontend/vite.config.ts) persiunčia `/api` ir `/health` užklausas į `http://127.0.0.1:5070`.

Norėdami sustabdyti API ir sąsają, abiejuose terminaluose paspauskite `Ctrl+C`. Projekto šaknyje vykdykite `docker compose stop`. Komanda `docker compose down -v` pašalina ir duomenų tomą.

## L1 · REST API

Vienas parkas turi daug jėgainių, o viena jėgainė gali turėti daug gedimų. API tikrina, ar adrese nurodyta jėgainė priklauso parkui ir ar gedimas priklauso jėgainei.

| Objektas | Sąrašas ir kūrimas (`GET`, `POST`) | Vienas įrašas (`GET`, `PUT`, `DELETE`) |
| --- | --- | --- |
| Parkas | `/api/parks` | `/api/parks/{parkId}` |
| Jėgainė | `/api/parks/{parkId}/turbines` | `/api/parks/{parkId}/turbines/{turbineId}` |
| Gedimas | `/api/parks/{parkId}/turbines/{turbineId}/faults` | `/api/parks/{parkId}/turbines/{turbineId}/faults/{faultId}` |

Šios 15 operacijų aprašytos [L1 dokumentacijoje](docs/L1_API.md). Sąrašai palaiko paiešką (`search`), būsenos filtrą (`status`) ir puslapiavimą (`page`, `pageSize` nuo 1 iki 100). Gedimus galima filtruoti ir pagal prioritetą. Navigacijos nuorodos `links` išlaiko pasirinktus filtrus.

```http
GET /api/parks/1/turbines/2/faults?priority=high&page=1&pageSize=10
Authorization: Bearer <JWT>
```

`GET /api/parks/{parkId}/summary` sujungia parko, jėgainių ir gedimų duomenis. Aktyviais laikomi nauji (`new`) ir vykdomi (`in_progress`) gedimai. Jei parke dar yra jėgainių arba jėgainėje liko gedimų, šalinimo užklausa grąžina `409`.

## L2 · Prisijungimas ir prieigos valdymas

| Metodas | Kelias | Paskirtis |
| --- | --- | --- |
| POST | `/api/auth/register` | Sukurti techniko paskyrą |
| POST | `/api/auth/login` | Gauti prieigos ir atnaujinimo žetonus |
| POST | `/api/auth/refresh` | Pakeisti atnaujinimo žetoną nauja žetonų pora |
| POST | `/api/auth/logout` | Atšaukti visas naudotojo sesijas |
| GET | `/api/auth/me` | Gauti profilį ir parkų narystes |
| GET | `/api/users` | Peržiūrėti paskyras |
| PUT | `/api/users/{userId}/role` | Keisti vaidmenį |
| GET, POST | `/api/parks/{parkId}/members` | Peržiūrėti narius arba pridėti narį |
| DELETE | `/api/parks/{parkId}/members/{userId}` | Panaikinti narystę |
| GET | `/api/parks/{parkId}/technicians` | Gauti aktyvius parko technikus |
| GET, PUT | `/api/parks/{parkId}/turbines/{turbineId}/faults/{faultId}/assignment` | Sužinoti arba paskirti atsakingą techniką |

Pagal numatytuosius nustatymus JWT galioja 15 minučių, atnaujinimo žetonas – 7 dienas. „MySQL“ saugoma tik atnaujinimo žetono SHA-256 maišos reikšmė. Atsijungus serveris padidina `TokenVersion` ir atšaukia aktyvius atnaujinimo žetonus. `401` reiškia, kad nepavyko patvirtinti tapatybės, o `403` – kad prisijungusiam naudotojui trūksta teisių.

## L3 · Naudotojo sąsaja

Apžvalgoje rodomi parkų, jėgainių ir aktyvių gedimų skaičiai. Pasirinkus parką galima atverti jėgaines, o pasirinkus jėgainę – jos gedimų sąrašą. Kūrimo ir redagavimo formos atveriamos modaliniuose languose. Mažame ekrane šoninis meniu suskleidžiamas.

**Sąsajos eskizai** · [Apžvalga](docs/wireframes/01-dashboard.svg) · [Parkai](docs/wireframes/02-parks.svg) · [Gedimo registravimas](docs/wireframes/03-fault-modal.svg)

## Testavimas

**Visą „Postman“ kolekciją vykdykite tik su atskira vietine demonstracine duomenų baze.** Ji sukuria naudotojų paskyras, keičia narystes ir bando pašalinti parką Nr. 1. Jei parke nėra jėgainių, šalinimas gali pavykti.

1. Importuokite [„WindGuard“ kolekciją](postman/WindGuard-L1.postman_collection.json) į „Postman“.
2. Skiltyje **Variables** nustatykite `baseUrl` į `http://localhost:5070`. Įrašykite vietinius `adminEmail` ir `adminPassword` bei atskirą `testPassword` iš 12–128 simbolių. Patikrinkite, ar pasirinkta aplinka neperrašo šių reikšmių.
3. Patikrinkite, kad demonstracinis parkas Nr. 1 egzistuoja ir turi jėgainių. Kolekciją paleiskite vieną kartą pradine tvarka, kad žetonai ir sukurti identifikatoriai būtų perduoti kitoms užklausoms.

| Aplankas | Užklausos | Tikrinama |
| --- | ---: | --- |
| 00 | 15 | Prisijungimas, vaidmenys, prieiga prie parko, žetonų atnaujinimas ir atšaukimas |
| 01 | 15 | Parko, jėgainės ir gedimo kūrimas, peržiūra, keitimas ir šalinimas |
| 02 | 7 | Suvestinė ir numatytos klaidos |

37 užklausos apima ir neigiamus atvejus. Vertinkite `Passed` ir `Failed` rezultatus, nes dalis testų tikisi `400`, `401`, `403`, `404` arba `409`.

[API patikra](.github/workflows/backend-build.yml) naudoja „MySQL“ ir vykdo [CRUD testus](scripts/smoke-test.sh) bei [prieigos testus](scripts/auth-test.sh). [Sąsajos patikra](.github/workflows/frontend-build.yml) vykdo `npm ci` ir `npm run build` bei tikrina sugeneruotus failus.

## Diegimas ir duomenų bazė

- **API.** [Rankinė „GitHub Actions“ diegimo eiga](.github/workflows/deploy-azure.yml) skirta esamai „Azure App Service“ programai. Ji paleidžiama iš `main` ir nekuria naujų debesijos išteklių. [„Azure“ konfigūracija](infra/azure/README.md) aprašo būtinus nustatymus.
- **Svetainė.** Prieš vykdydami `npm run build` aplanke `frontend` nustatykite `VITE_API_BASE_URL` į API adresą `https://app-windguard-api-cafkd4ctdvfgczgu.swedencentral-01.azurewebsites.net`. Aplanko `frontend/dist` turinys publikuojamas „Azure Blob Storage“ konteineryje `$web`. API CORS nustatymuose leidžiama svetainės kilmė `https://stwindguardstudent.z1.web.core.windows.net`.
- **Schema.** Kai įjungtas `Database:InitializeOnStartup`, API naudoja `EnsureCreated` ir [papildomą schemos inicijavimą](backend/WindGuard.Api/Data/AuthSchemaInitializer.cs) naudotojų, narysčių, žetonų ir gedimų priskyrimo lentelėms. `EnsureCreated` neatnaujina esamų lentelių struktūros. Prieš keisdami schemą paruoškite atsarginę kopiją ir migraciją.
