# WindGuard – L1 API specifikacija ir atsiskaitymas

## 1. Domeno modelis

Hierarchija: **WindPark (1) → (N) WindTurbine (1) → (N) FaultReport**. Tai trys savarankiški dalykinės srities objektai, naudotojo esybė į jų skaičių neįtraukiama.

- WindPark: id, name, location, description, status, createdAt.
- WindTurbine: id, parkId, name, manufacturer, model, ratedPowerKw, status, createdAt.
- FaultReport: id, turbineId, title, description, priority, status, reportedAt.

## 2. Visi 15 privalomų API metodų

| Nr. | HTTP | REST adresas | Sėkmės kodas |
|---|---|---|---|
| 1 | GET | /api/parks | 200 |
| 2 | POST | /api/parks | 201 |
| 3 | GET | /api/parks/{parkId} | 200 |
| 4 | PUT | /api/parks/{parkId} | 200 |
| 5 | DELETE | /api/parks/{parkId} | 204 |
| 6 | GET | /api/parks/{parkId}/turbines | 200 |
| 7 | POST | /api/parks/{parkId}/turbines | 201 |
| 8 | GET | /api/parks/{parkId}/turbines/{turbineId} | 200 |
| 9 | PUT | /api/parks/{parkId}/turbines/{turbineId} | 200 |
| 10 | DELETE | /api/parks/{parkId}/turbines/{turbineId} | 204 |
| 11 | GET | /api/parks/{parkId}/turbines/{turbineId}/faults | 200 |
| 12 | POST | /api/parks/{parkId}/turbines/{turbineId}/faults | 201 |
| 13 | GET | /api/parks/{parkId}/turbines/{turbineId}/faults/{faultId} | 200 |
| 14 | PUT | /api/parks/{parkId}/turbines/{turbineId}/faults/{faultId} | 200 |
| 15 | DELETE | /api/parks/{parkId}/turbines/{turbineId}/faults/{faultId} | 204 |

Papildomai: GET /api/parks/{parkId}/summary (suvestinė iš parko, jėgainių ir gedimų) bei GET /health.

## 3. Užklausų JSON pavyzdžiai

Parko kūrimas (POST /api/parks):

    {
      "name": "Demonstracinis pajūrio parkas",
      "location": "Šilutės rajonas",
      "description": "L1 pavyzdys",
      "status": "active"
    }

Jėgainės kūrimas (POST /api/parks/1/turbines):

    {
      "name": "WT-L1-01",
      "manufacturer": "Vestas",
      "model": "V126",
      "ratedPowerKw": 3450,
      "status": "operating"
    }

Gedimo kūrimas (POST /api/parks/1/turbines/1/faults):

    {
      "title": "Padidėjusi generatoriaus temperatūra",
      "description": "Patikros metu aptikta generatoriaus perkaitimo rizika.",
      "priority": "high",
      "status": "new"
    }

Sukūrimo atsakyme yra 201, Location antraštė ir JSON resursas su hypermedia links.

## 4. Filtravimas / puslapiavimas

- GET /api/parks?page=1&pageSize=5&status=active
- GET /api/parks/1/turbines?search=Vestas&status=operating
- GET /api/parks/1/turbines/1/faults?priority=high&status=new&page=1&pageSize=5

Kolekcijų atsakymai turi items, page, pageSize, total, totalPages ir links (self, previous, next). Nuorodose išlaikomi aktyvūs filtrai.

## 5. HTTP semantika

- 200 – GET, PUT;
- 201 – POST su Location;
- 204 – DELETE be atsakymo turinio;
- 400 – neteisingas statusas ar prioritetas, tušti arba vien tarpų laukai, page=0 ar pageSize=101;
- 404 – neegzistuojantis objektas, neteisinga parko, jėgainės ir gedimo hierarchija;
- 409 – dubliuojamas jėgainės pavadinimas to paties parko ribose arba neleistinas tėvinio įrašo šalinimas.

## 6. Vertinimo kriterijų atitiktis

| Reikalavimas | Implementacija |
|---|---|
| 3 domeno objektai ir CRUD/LIST | Parkai / jėgainės / gedimai (15 metodų) |
| 1:N hierarchija | Parkas → jėgainė → gedimas |
| Hierarchinis REST URI | /api/parks/{p}/turbines/{t}/faults/{f} |
| Filtravimas ir puslapiavimas | GET kolekcijų query parametrai |
| Hypermedia | links kiekviename resurse ir sąrašų navigacijoje |
| Apjungtas resursas | GET /api/parks/{parkId}/summary |
| Prasmingi DB įrašai | 5 parkai, 10 jėgainių, 20 gedimų (tuščioje DB) |
| OpenAPI kiekvienam metodui | /swagger/v1/swagger.json ir /docs |
| Postman rinkinys | postman/WindGuard-L1.postman_collection.json |
| Demonstracija ir klaidų testai | GitHub Actions / scripts/smoke-test.sh |
| Git saugykla | Denis13569/Svetaine |

Visoms 15 operacijų reikia JWT. Prisijunkite per POST /api/auth/login ir siųskite antraštę `Authorization: Bearer <accessToken>`. Prieiga priklauso nuo rolės ir parko narystės. Be galiojančio žetono API grąžina 401, o neturint teisių – 403. Swagger dokumentacija pasiekiama kūrimo aplinkoje.
