# L3 – WindGuard naudotojo sąsaja

## Prototipai ir ekranai

Trijų skirtingų sąsajos ekranų *wireframe* parengti SVG formatu (vektorinis projektavimo įrankio formatas, redaguojamas Figma / Inkscape):

1. [Apžvalgos ekranas](wireframes/01-dashboard.svg) – statistikos kortelės, parkų sąrašas, techninės būklės suvestinė.
2. [Parkų sąrašas](wireframes/02-parks.svg) – filtrai, parkų kortelės, būsenos, navigacija.
3. [Gedimų ekranas ir modalinė forma](wireframes/03-fault-modal.svg) – gedimų sąrašas, įvedimo forma, prioritetas.

## Atitiktis kriterijams

| Reikalavimas | Realizacija |
|---|---|
| React klientas tikram REST API | `frontend/src/api.ts`, `frontend/src/auth/AuthProvider.tsx` |
| 3 objektų CRUD ir LIST | `ParksPage.tsx`, `TurbinesPage.tsx`, `FaultsPage.tsx` |
| Register / login / logout / refresh | `AuthPage.tsx` + sesijos teikiklis |
| 4+ įvedimo tipai | text, number, textarea, select, radio, email, password |
| Modalai | `frontend/src/components/UI.tsx` |
| Responsive breakpoint | `frontend/src/styles.css` 1200, 1000, 768, 420 px |
| Mobile hamburger | `AppShell.tsx` + `.sidebar--open` |
| Paveikslėlis su max-width | `frontend/public/wind-farm.svg` + `.auth-showcase__image` |
| SVG ikonėlės | lucide-react komponentai |
| Header, content, footer | `AppShell.tsx` |
| Nestandartinis šriftas | Google Fonts Manrope + DM Sans |
| Animacijos ir feedback | CSS transitions/keyframes, `ToastProvider.tsx` |
| Git repo ir README | `frontend/README.md`, GitHub saugykla |
| Azure publikavimas | Konfigūracija paruošta, **dar neatliktas** |

## Duomenų srautai

React UI → API klientas → ASP.NET Core REST → EF Core → MySQL. Prieigai naudojamas JWT su sub/role; 401 atveju atliekamas refresh. Serveris tikrina narystę parke ir priskirtą techniką.

## Demonstravimo eiga

1. Prisijunkite administratoriumi; patikrinkite Dashboard ir parkų sąrašą.
2. Sukurkite parką, pridėkite jėgainę ir gedimą; parodykite filtrus ir redagavimo modalus.
3. Prisiregistruokite kaip technikas; administratorius priskiria parką.
4. Prisijunkite kaip valdytojas; paskirkite gedimą technikui. Prisijungus techniku leiskite redaguoti tik priskirtą gedimą.
5. Atsijunkite ir parodykite `401`; techniku pabandykite valdytojo veiksmą – `403`.
6. Mobiliojoje naršyklės peržiūroje parodykite hamburgerį ir formų prisitaikymą.
7. Azure dalis pateikiama tik tada, kai front ir backend tikrai pasiekiami per HTTPS.
