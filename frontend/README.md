# WindGuard frontend – 3 laboratorinis darbas

React 19 + TypeScript + Vite. Sąsaja naudoja tikrus ASP.NET Core L2 REST API metodus.

## Lokalus paleidimas (Windows PowerShell)

1. GitHub saugykloje naudokite šaką `feature/l3-react-typescript-ui`.
2. Paleiskite MySQL: `docker compose up -d --wait` (šakniniame kataloge).
3. Pagal pagrindinio README nustatykite JWT ir administratoriaus user-secrets, paleiskite backend:
   `dotnet run --project backend/WindGuard.Api/WindGuard.Api.csproj --launch-profile http`
4. Atskirame PowerShell lange:

```powershell
cd frontend
npm install
npm run dev
```

Atverkite **http://localhost:5173**. Vite persiunčia `/api` užklausas į `http://127.0.0.1:5070`; atskiros CORS konfigūracijos lokaliam proxy nereikia.

## Ką galima daryti UI?

- Prisijungti / registruotis, matyti rolę, atsijungti.
- Automatiškai atnaujinti pasibaigusį access token naudojant refresh token.
- Apžvalgoje peržiūrėti parko, jėgainių ir gedimų statistiką.
- Parkai: LIST / READ / CREATE / UPDATE / DELETE (rolėmis ribojama).
- Jėgainės kiekviename parke: LIST / READ / CREATE / UPDATE / DELETE.
- Gedimai kiekvienoje jėgainėje: LIST / READ / CREATE / UPDATE / DELETE.
- Gedimų priskyrimas technikui (administratorius arba valdytojas).
- Naudotojai: administratoriaus rolės keitimas ir parkų narystės valdymas.
- Sąrašų filtrai ir serverio puslapiavimas, modaliniai langai bei klaidų/sėkmės pranešimai.

**Svarbu:** serveris atlieka galutinį teisių tikrinimą; paslėptas UI mygtukas nėra saugumo mechanizmas.

## Naudotojo rolės

| Rolė | Sąsajos galimybės |
|---|---|
| administrator | Visi parkai, jėgainės, gedimai, naudotojų rolės ir parko narystės |
| manager | Tik priskirtų parkų redagavimas, jėgainės ir gedimai, techniko priskyrimas |
| technician | Tik priskirtų parkų peržiūra ir naujų gedimų registravimas; redaguoja jam priskirtus gedimus |

Serveris neleidžia šalinti parko, turinčio jėgainių, ir jėgainės, turinčios gedimų.

## Dizaino ir vertinimo kriterijai

- Ne mažiau kaip 4 įvedimo tipai: `input[type=text]`, `input[type=number]`, `textarea`, `select`, `input[type=radio]`, taip pat `input[type=email/password/search]`.
- CSS breakpoint: **1200, 1000, 768 ir 420 px**; hamburgeris <= 1000 px.
- Header / content / footer, ikonėlės iš lucide-react (SVG), originalus responsive `public/wind-farm.svg` paveikslėlis (`max-width: 100%`).
- Google Fonts: Manrope ir DM Sans, su sisteminėmis atsarginėmis alternatyvomis.
- Modalai CRUD ir šalinimui, Escape ir focus trap, CSS hover/įkėlimo/pranešimų animacijos, `prefers-reduced-motion`.
- Trijų ekrano vaizdų wireframe: [01 Dashboard](../docs/wireframes/01-dashboard.svg), [02 Parkai](../docs/wireframes/02-parks.svg), [03 Gedimo forma](../docs/wireframes/03-fault-modal.svg).

## API ir sesijos saugumas

`src/auth/AuthProvider.tsx` siunčia JWT per `Authorization: Bearer`; gauna refresh token iš `POST /api/auth/refresh` ir pakeičia seną porą. Saugojimas `sessionStorage` galioja vieno naršyklės skirtuko sesijai. Tai tinka laboratoriniam darbui, tačiau JavaScript saugomi žetonai yra pažeidžiami XSS; produkcijoje rekomenduojamas refresh token `HttpOnly + Secure + SameSite` slapukas arba backend-for-frontend modelis.

## Azure (dar nepublikuota)

- Prieš talpinant API reikia App Service ir Azure Database for MySQL; backend diegimas aprašytas [infra/azure/README.md](../infra/azure/README.md).
- React galima talpinti **Azure Static Web Apps**. Vite build metu nurodykite `VITE_API_BASE_URL=https://YOUR-BACKEND.azurewebsites.net`; tuomet vykdykite `npm run build` (`dist/`).
- Konfigūruokite ASP.NET Core App Service aplinkos reikšmę `Cors__AllowedOrigins__0=https://YOUR-FRONTEND.azurestaticapps.net`.
- `public/staticwebapp.config.json` Vite automatiškai nukopijuoja į `dist`; jame yra SPA route fallback.
- **Azure ištekliai nebuvo kuriami**. Prieš pateikiant reikia atskirai patikrinti frontend ir backend HTTPS pasiekiamumą.

## Testavimas

`npm run build` tikrina TypeScript ir sukuria production assets. GitHub Actions workflow `frontend-build.yml` atlieka tą patį automatiškai. API integraciniai testai saugomi `scripts/auth-test.sh`.
