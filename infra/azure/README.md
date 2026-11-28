# Azure: WindGuard API talpinimas (2 laboratorinis)

## Būsena

Šiame GitHub projekte **paruoštas diegimo kodas ir instrukcija**, tačiau Azure App Service ir MySQL ištekliai automatiškai nekuriami. Tam reikia Azure prenumeratos ir aiškaus sprendimo dėl galimų išlaidų. Ataskaitoje nerašykite, kad programa jau pasiekiama Azure, kol to nepatikrinote tikru HTTPS adresu.

## Siūlomi Azure ištekliai

1. **Azure App Service (Linux, .NET 10)** – ASP.NET Core API.
2. **Azure Database for MySQL Flexible Server** – reliacinė DB, schema windguard. Pageidautina privati tinklo prieiga; jei demonstracijai leidžiama vieša, apribokite ugniasienę pagal išeinančius App Service IP ir naudokite TLS.
3. **Application Settings / Key Vault** – prisijungimo duomenims ir JWT raktui, ne GitHub failams.
4. **GitHub Actions + OpenID Connect** – publikuoti tik patvirtintą main šakos kodą į jau veikiantį App Service.

## App Service aplinkos kintamieji

| Pavadinimas | Reikšmė |
|---|---|
| ASPNETCORE_ENVIRONMENT | Production |
| ConnectionStrings__WindGuard | Server=JUSU_MYSQL_HOST;Port=3306;Database=windguard;User=DB_USER;Password=DB_PASSWORD;SslMode=Required |
| Jwt__Issuer | WindGuard |
| Jwt__Audience | WindGuard.Client |
| Jwt__SigningKey | 48–64 atsitiktinių baitų (Base64 ar kita ilga atsitiktinė UTF-8 eilutė) |
| BootstrapAdmin__Email | Tikras pradinio administratoriaus el. paštas |
| BootstrapAdmin__Password | Unikalus bent 12 simbolių slaptažodis, po pirmojo paleidimo pašalinkite |
| Database__InitializeOnStartup | true pirmam diegimui ir L1→L2 atnaujinimui; vėliau false |

**Slaptų reikšmių niekada nedėkite į appsettings.json, GitHub README ar viešas Postman kolekcijas.** Demonstracinis CI raktas ir slaptažodžiai nėra produkciniai.

Užtikrinkite App Service HTTPS-only nustatymą. Prieš DB schemos keitimą pasidarykite atsarginę kopiją. Šioje laboratorinėje versijoje schema pritaikoma su EnsureCreated ir CREATE TABLE IF NOT EXISTS – produkciniam projektui vėliau būtinos valdomos EF Core migracijos.

## GitHub Actions rankinis publikavimas

1. Azure portale sukurkite App Service ir MySQL Flexible Server, sukonfigūruokite jų tinklą ir App Service nustatymus.
2. Microsoft Entra sukurkite OIDC/federated credential, kurios GitHub subjektas: repo:Denis13569/Svetaine:ref:refs/heads/main. Audience: api://AzureADTokenExchange. Suteikite minimalias leidžiamas teises tam App Service ištekliui.
3. GitHub saugykloje Settings → Secrets and variables → Actions sukurkite:
   - Secrets: AZURE_CLIENT_ID, AZURE_TENANT_ID, AZURE_SUBSCRIPTION_ID;
   - Variables: AZURE_WEBAPP_NAME (jau veikiančio App Service pavadinimas).
4. Pirmiau sujunkite L2 PR į main, patikrinkite build ir testus.
5. GitHub Actions meniu pasirinkite **Deploy WindGuard backend to Azure (manual)** → Run workflow, pasirinkus main.
6. Po publikavimo išbandykite HTTPS API.

Workflow naudoja OIDC, todėl GitHub nereikia saugoti ilgai galiojančio Azure slapto rakto. Jis **nesukuria** App Service ar MySQL ir nepaleidžiamas nuo paprasto push.

## Kaip įsitikinti, kad debesies API veikia?

- POST https://JUSU-PROJEKTAS.azurewebsites.net/api/auth/login turi grąžinti 200 su JWT, kai duomenys teisingi.
- GET /api/parks be Authorization turi grąžinti 401.
- GET /api/parks su galiojančiu JWT turi grąžinti 200.
- Svetimo parko GET turi grąžinti 403.
- POST /api/auth/refresh turi grąžinti naują porą; POST /api/auth/logout turi atšaukti sesiją.

Swagger UI numatytas tik Development režimu. Produkcijoje prieigos taškus galima demonstruoti Postman.

## Oficialūs Azure šaltiniai

- https://learn.microsoft.com/en-us/azure/app-service/deploy-github-actions
- https://learn.microsoft.com/en-us/azure/app-service/configure-common
- https://learn.microsoft.com/en-us/azure/app-service/quickstart-dotnetcore

**Pastaba:** L3 metu atskirai diegsime React + TypeScript frontend; dabar rūpinamės tik backend.
