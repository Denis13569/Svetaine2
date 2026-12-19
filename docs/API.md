# „WindGuard“ REST API

[OpenAPI 3.0.4 specifikacija](api-spec.yaml) · 30 operacijų · 19 kelių šablonų

Pavyzdžiuose naudojamas vietinis serveris `http://localhost:5070`. Prieš bandymą pakeiskite ID ir žetonus savo aplinkos reikšmėmis. Sąrašams galima nurodyti `page` ir `pageSize` (1–100). Naujam technikui administratorius turi suteikti parko narystę.

## Operacijos

| Metodas ir kelias | Veiksmas | HTTP kodai |
|---|---|---|
| `POST /api/auth/register` | [Registruoti paskyrą](#op1) | 201, 400, 409, 415 |
| `POST /api/auth/login` | [Prisijungti](#op2) | 200, 400, 401, 415 |
| `POST /api/auth/refresh` | [Atnaujinti sesiją](#op3) | 200, 400, 401, 415 |
| `GET /api/auth/me` | [Gauti savo profilį](#op4) | 200, 401 |
| `POST /api/auth/logout` | [Atsijungti](#op5) | 204, 401 |
| `GET /health` | [Patikrinti API būseną](#op6) | 200, 503 |
| `GET /api/parks` | [Atrinkti parkus](#op7) | 200, 400, 401 |
| `POST /api/parks` | [Sukurti parką](#op8) | 201, 400, 401, 403, 415 |
| `GET /api/parks/{parkId}` | [Gauti parką](#op9) | 200, 401, 403, 404 |
| `PUT /api/parks/{parkId}` | [Atnaujinti parką](#op10) | 200, 400, 401, 403, 404, 415 |
| `DELETE /api/parks/{parkId}` | [Pašalinti parką](#op11) | 204, 401, 403, 404, 409 |
| `GET /api/parks/{parkId}/turbines` | [Atrinkti jėgaines](#op12) | 200, 400, 401, 403, 404 |
| `POST /api/parks/{parkId}/turbines` | [Sukurti jėgainę](#op13) | 201, 400, 401, 403, 404, 409, 415 |
| `GET /api/parks/{parkId}/turbines/{turbineId}` | [Gauti jėgainę](#op14) | 200, 401, 403, 404 |
| `PUT /api/parks/{parkId}/turbines/{turbineId}` | [Atnaujinti jėgainę](#op15) | 200, 400, 401, 403, 404, 409, 415 |
| `DELETE /api/parks/{parkId}/turbines/{turbineId}` | [Pašalinti jėgainę](#op16) | 204, 401, 403, 404, 409 |
| `GET /api/parks/{parkId}/turbines/{turbineId}/faults` | [Atrinkti gedimus](#op17) | 200, 400, 401, 403, 404 |
| `POST /api/parks/{parkId}/turbines/{turbineId}/faults` | [Sukurti gedimą](#op18) | 201, 400, 401, 403, 404, 415 |
| `GET /api/parks/{parkId}/turbines/{turbineId}/faults/{faultId}` | [Gauti gedimą](#op19) | 200, 401, 403, 404 |
| `PUT /api/parks/{parkId}/turbines/{turbineId}/faults/{faultId}` | [Atnaujinti gedimą](#op20) | 200, 400, 401, 403, 404, 415 |
| `DELETE /api/parks/{parkId}/turbines/{turbineId}/faults/{faultId}` | [Pašalinti gedimą](#op21) | 204, 401, 403, 404 |
| `GET /api/parks/{parkId}/summary` | [Gauti parko suvestinę](#op22) | 200, 401, 403, 404 |
| `GET /api/parks/{parkId}/turbines/{turbineId}/faults/{faultId}/assignment` | [Sužinoti, kas atsakingas](#op23) | 200, 401, 403, 404 |
| `PUT /api/parks/{parkId}/turbines/{turbineId}/faults/{faultId}/assignment` | [Paskirti techniką](#op24) | 200, 400, 401, 403, 404, 409, 415 |
| `GET /api/parks/{parkId}/technicians` | [Atrinkti parko technikus](#op25) | 200, 401, 403, 404 |
| `GET /api/users` | [Peržiūrėti naudotojus](#op26) | 200, 401, 403 |
| `PUT /api/users/{userId}/role` | [Pakeisti vaidmenį](#op27) | 200, 400, 401, 403, 404, 409, 415 |
| `GET /api/parks/{parkId}/members` | [Peržiūrėti parko narius](#op28) | 200, 401, 403, 404 |
| `POST /api/parks/{parkId}/members` | [Suteikti prieigą prie parko](#op29) | 201, 400, 401, 403, 404, 409, 415 |
| `DELETE /api/parks/{parkId}/members/{userId}` | [Panaikinti narystę](#op30) | 204, 401, 403, 404 |

<a id="op1"></a>

## 1. Registruoti paskyrą

Vieša. Naujam naudotojui suteikiamas techniko vaidmuo. Pasikartojantis el. paštas sukelia konfliktą.

**Užklausa**

```http
POST /api/auth/register HTTP/1.1
Host: localhost:5070
Content-Type: application/json

{
  "email": "ieva@example.org",
  "password": "TikPavyzdys-2026",
  "displayName": "Ieva Vėja"
}
```

**Atsakymas HTTP 201**

```json
{
  "accessToken": "demo.jwt.1",
  "refreshToken": "demo-refresh-1",
  "tokenType": "Bearer",
  "expiresInSeconds": 900,
  "role": "technician",
  "userId": 7
}
```

**Galimi klaidų kodai**

- `400` Netinkami duomenys arba parametrai
- `409` Duomenų konfliktas
- `415` Nepalaikomas užklausos turinio tipas

<a id="op2"></a>

## 2. Prisijungti

Vieša. Teisingai įvedus el. paštą ir slaptažodį grąžinami du žetonai.

**Užklausa**

```http
POST /api/auth/login HTTP/1.1
Host: localhost:5070
Content-Type: application/json

{
  "email": "ieva@example.org",
  "password": "TikPavyzdys-2026"
}
```

**Atsakymas HTTP 200**

```json
{
  "accessToken": "demo.jwt.1",
  "refreshToken": "demo-refresh-1",
  "tokenType": "Bearer",
  "expiresInSeconds": 900,
  "role": "technician",
  "userId": 7
}
```

**Galimi klaidų kodai**

- `400` Netinkami duomenys arba parametrai
- `401` Neteisingi prisijungimo duomenys arba negaliojantis žetonas
- `415` Nepalaikomas užklausos turinio tipas

<a id="op3"></a>

## 3. Atnaujinti sesiją

JWT nereikia. Sėkmingai panaudotas atnaujinimo žetonas antrą kartą nebegalioja.

**Užklausa**

```http
POST /api/auth/refresh HTTP/1.1
Host: localhost:5070
Content-Type: application/json

{
  "refreshToken": "demo-refresh-1"
}
```

**Atsakymas HTTP 200**

```json
{
  "accessToken": "demo.jwt.2",
  "refreshToken": "demo-refresh-2",
  "tokenType": "Bearer",
  "expiresInSeconds": 900,
  "role": "technician",
  "userId": 7
}
```

**Galimi klaidų kodai**

- `400` Netinkami duomenys arba parametrai
- `401` Neteisingi prisijungimo duomenys arba negaliojantis žetonas
- `415` Nepalaikomas užklausos turinio tipas

<a id="op4"></a>

## 4. Gauti savo profilį

Prisijungusiam naudotojui grąžinamas jo vaidmuo ir parkų narystės.

**Užklausa**

```http
GET /api/auth/me HTTP/1.1
Host: localhost:5070
Authorization: Bearer <JWT>
```

**Atsakymas HTTP 200**

```json
{
  "id": 7,
  "email": "ieva@example.org",
  "displayName": "Ieva Vėja",
  "role": "technician",
  "isActive": true,
  "parkIds": [
    1
  ]
}
```

**Galimi klaidų kodai**

- `401` Neteisingi prisijungimo duomenys arba negaliojantis žetonas

<a id="op5"></a>

## 5. Atsijungti

Atšaukiami visi prisijungusio naudotojo prieigos ir atnaujinimo žetonai.

**Užklausa**

```http
POST /api/auth/logout HTTP/1.1
Host: localhost:5070
Authorization: Bearer <JWT>
```

**Atsakymas HTTP 204** · be kūno

**Galimi klaidų kodai**

- `401` Neteisingi prisijungimo duomenys arba negaliojantis žetonas

<a id="op6"></a>

## 6. Patikrinti API būseną

Vieša. API patikrina ryšį su „MySQL“. Jei ryšio nėra, grąžina 503.

**Užklausa**

```http
GET /health HTTP/1.1
Host: localhost:5070
```

**Atsakymas HTTP 200**

```json
{
  "status": "healthy"
}
```

**Galimi klaidų kodai**

- `503` Nepavyko prisijungti prie duomenų bazės

<a id="op7"></a>

## 7. Atrinkti parkus

Prisijungęs naudotojas mato jam prieinamus parkus. Galima nurodyti paieškos tekstą ir būseną.

**Užklausa**

```http
GET /api/parks?page=1&pageSize=10 HTTP/1.1
Host: localhost:5070
Authorization: Bearer <JWT>
```

**Atsakymas HTTP 200**

```json
{
  "items": [
    {
      "name": "Šilutės parkas",
      "location": "Šilutė",
      "description": "Pajūrio zona",
      "status": "active",
      "id": 1,
      "createdAt": "2026-12-10T09:00:00Z",
      "links": {
        "self": {
          "href": "/api/parks/1"
        },
        "turbines": {
          "href": "/api/parks/1/turbines"
        },
        "summary": {
          "href": "/api/parks/1/summary"
        }
      }
    }
  ],
  "page": 1,
  "pageSize": 10,
  "total": 1,
  "totalPages": 1,
  "links": {
    "self": {
      "href": "/api/parks?page=1&pageSize=10"
    }
  }
}
```

**Galimi klaidų kodai**

- `400` Netinkami duomenys arba parametrai
- `401` Neteisingi prisijungimo duomenys arba negaliojantis žetonas

<a id="op8"></a>

## 8. Sukurti parką

Tik administratorius.

**Užklausa**

```http
POST /api/parks HTTP/1.1
Host: localhost:5070
Authorization: Bearer <JWT>
Content-Type: application/json

{
  "name": "Šilutės parkas",
  "location": "Šilutė",
  "description": "Pajūrio zona",
  "status": "active"
}
```

**Atsakymas HTTP 201**

```json
{
  "name": "Šilutės parkas",
  "location": "Šilutė",
  "description": "Pajūrio zona",
  "status": "active",
  "id": 1,
  "createdAt": "2026-12-10T09:00:00Z",
  "links": {
    "self": {
      "href": "/api/parks/1"
    },
    "turbines": {
      "href": "/api/parks/1/turbines"
    },
    "summary": {
      "href": "/api/parks/1/summary"
    }
  }
}
```

**Galimi klaidų kodai**

- `400` Netinkami duomenys arba parametrai
- `401` Neteisingi prisijungimo duomenys arba negaliojantis žetonas
- `403` Trūksta teisių
- `415` Nepalaikomas užklausos turinio tipas

<a id="op9"></a>

## 9. Gauti parką

Parko narys arba administratorius. Tikrinamas visas kelias iki įrašo.

**Užklausa**

```http
GET /api/parks/1 HTTP/1.1
Host: localhost:5070
Authorization: Bearer <JWT>
```

**Atsakymas HTTP 200**

```json
{
  "name": "Šilutės parkas",
  "location": "Šilutė",
  "description": "Pajūrio zona",
  "status": "active",
  "id": 1,
  "createdAt": "2026-12-10T09:00:00Z",
  "links": {
    "self": {
      "href": "/api/parks/1"
    },
    "turbines": {
      "href": "/api/parks/1/turbines"
    },
    "summary": {
      "href": "/api/parks/1/summary"
    }
  }
}
```

**Galimi klaidų kodai**

- `401` Neteisingi prisijungimo duomenys arba negaliojantis žetonas
- `403` Trūksta teisių
- `404` Išteklius nerastas

<a id="op10"></a>

## 10. Atnaujinti parką

Administratorius arba priskirtas valdytojas.

**Užklausa**

```http
PUT /api/parks/1 HTTP/1.1
Host: localhost:5070
Authorization: Bearer <JWT>
Content-Type: application/json

{
  "name": "Šilutės parkas",
  "location": "Šilutė",
  "description": "Pajūrio zona",
  "status": "inactive"
}
```

**Atsakymas HTTP 200**

```json
{
  "name": "Šilutės parkas",
  "location": "Šilutė",
  "description": "Pajūrio zona",
  "status": "inactive",
  "id": 1,
  "createdAt": "2026-12-10T09:00:00Z",
  "links": {
    "self": {
      "href": "/api/parks/1"
    },
    "turbines": {
      "href": "/api/parks/1/turbines"
    },
    "summary": {
      "href": "/api/parks/1/summary"
    }
  }
}
```

**Galimi klaidų kodai**

- `400` Netinkami duomenys arba parametrai
- `401` Neteisingi prisijungimo duomenys arba negaliojantis žetonas
- `403` Trūksta teisių
- `404` Išteklius nerastas
- `415` Nepalaikomas užklausos turinio tipas

<a id="op11"></a>

## 11. Pašalinti parką

Tik administratorius. Parke neturi likti jėgainių.

**Užklausa**

```http
DELETE /api/parks/1 HTTP/1.1
Host: localhost:5070
Authorization: Bearer <JWT>
```

**Atsakymas HTTP 204** · be kūno

**Galimi klaidų kodai**

- `401` Neteisingi prisijungimo duomenys arba negaliojantis žetonas
- `403` Trūksta teisių
- `404` Išteklius nerastas
- `409` Duomenų konfliktas

<a id="op12"></a>

## 12. Atrinkti jėgaines

Parko narys arba administratorius. Galima nurodyti paieškos tekstą ir būseną.

**Užklausa**

```http
GET /api/parks/1/turbines?page=1&pageSize=10 HTTP/1.1
Host: localhost:5070
Authorization: Bearer <JWT>
```

**Atsakymas HTTP 200**

```json
{
  "items": [
    {
      "name": "ŠIL-01",
      "manufacturer": "Vestas",
      "model": "V126",
      "ratedPowerKw": 3450,
      "status": "operating",
      "id": 2,
      "parkId": 1,
      "createdAt": "2026-12-10T09:00:00Z",
      "links": {
        "self": {
          "href": "/api/parks/1/turbines/2"
        },
        "park": {
          "href": "/api/parks/1"
        },
        "faults": {
          "href": "/api/parks/1/turbines/2/faults"
        }
      }
    }
  ],
  "page": 1,
  "pageSize": 10,
  "total": 1,
  "totalPages": 1,
  "links": {
    "self": {
      "href": "/api/parks/1/turbines?page=1&pageSize=10"
    }
  }
}
```

**Galimi klaidų kodai**

- `400` Netinkami duomenys arba parametrai
- `401` Neteisingi prisijungimo duomenys arba negaliojantis žetonas
- `403` Trūksta teisių
- `404` Išteklius nerastas

<a id="op13"></a>

## 13. Sukurti jėgainę

Administratorius arba parko valdytojas. Pavadinimas parke turi būti unikalus.

**Užklausa**

```http
POST /api/parks/1/turbines HTTP/1.1
Host: localhost:5070
Authorization: Bearer <JWT>
Content-Type: application/json

{
  "name": "ŠIL-01",
  "manufacturer": "Vestas",
  "model": "V126",
  "ratedPowerKw": 3450,
  "status": "operating"
}
```

**Atsakymas HTTP 201**

```json
{
  "name": "ŠIL-01",
  "manufacturer": "Vestas",
  "model": "V126",
  "ratedPowerKw": 3450,
  "status": "operating",
  "id": 2,
  "parkId": 1,
  "createdAt": "2026-12-10T09:00:00Z",
  "links": {
    "self": {
      "href": "/api/parks/1/turbines/2"
    },
    "park": {
      "href": "/api/parks/1"
    },
    "faults": {
      "href": "/api/parks/1/turbines/2/faults"
    }
  }
}
```

**Galimi klaidų kodai**

- `400` Netinkami duomenys arba parametrai
- `401` Neteisingi prisijungimo duomenys arba negaliojantis žetonas
- `403` Trūksta teisių
- `404` Išteklius nerastas
- `409` Duomenų konfliktas
- `415` Nepalaikomas užklausos turinio tipas

<a id="op14"></a>

## 14. Gauti jėgainę

Parko narys arba administratorius. Tikrinamas visas kelias iki įrašo.

**Užklausa**

```http
GET /api/parks/1/turbines/2 HTTP/1.1
Host: localhost:5070
Authorization: Bearer <JWT>
```

**Atsakymas HTTP 200**

```json
{
  "name": "ŠIL-01",
  "manufacturer": "Vestas",
  "model": "V126",
  "ratedPowerKw": 3450,
  "status": "operating",
  "id": 2,
  "parkId": 1,
  "createdAt": "2026-12-10T09:00:00Z",
  "links": {
    "self": {
      "href": "/api/parks/1/turbines/2"
    },
    "park": {
      "href": "/api/parks/1"
    },
    "faults": {
      "href": "/api/parks/1/turbines/2/faults"
    }
  }
}
```

**Galimi klaidų kodai**

- `401` Neteisingi prisijungimo duomenys arba negaliojantis žetonas
- `403` Trūksta teisių
- `404` Išteklius nerastas

<a id="op15"></a>

## 15. Atnaujinti jėgainę

Administratorius arba parko valdytojas. Pavadinimas parke turi būti unikalus.

**Užklausa**

```http
PUT /api/parks/1/turbines/2 HTTP/1.1
Host: localhost:5070
Authorization: Bearer <JWT>
Content-Type: application/json

{
  "name": "ŠIL-01",
  "manufacturer": "Vestas",
  "model": "V126",
  "ratedPowerKw": 3450,
  "status": "maintenance"
}
```

**Atsakymas HTTP 200**

```json
{
  "name": "ŠIL-01",
  "manufacturer": "Vestas",
  "model": "V126",
  "ratedPowerKw": 3450,
  "status": "maintenance",
  "id": 2,
  "parkId": 1,
  "createdAt": "2026-12-10T09:00:00Z",
  "links": {
    "self": {
      "href": "/api/parks/1/turbines/2"
    },
    "park": {
      "href": "/api/parks/1"
    },
    "faults": {
      "href": "/api/parks/1/turbines/2/faults"
    }
  }
}
```

**Galimi klaidų kodai**

- `400` Netinkami duomenys arba parametrai
- `401` Neteisingi prisijungimo duomenys arba negaliojantis žetonas
- `403` Trūksta teisių
- `404` Išteklius nerastas
- `409` Duomenų konfliktas
- `415` Nepalaikomas užklausos turinio tipas

<a id="op16"></a>

## 16. Pašalinti jėgainę

Tik administratorius. Prieš šalinant reikia pašalinti gedimų įrašus.

**Užklausa**

```http
DELETE /api/parks/1/turbines/2 HTTP/1.1
Host: localhost:5070
Authorization: Bearer <JWT>
```

**Atsakymas HTTP 204** · be kūno

**Galimi klaidų kodai**

- `401` Neteisingi prisijungimo duomenys arba negaliojantis žetonas
- `403` Trūksta teisių
- `404` Išteklius nerastas
- `409` Duomenų konfliktas

<a id="op17"></a>

## 17. Atrinkti gedimus

Parko narys arba administratorius. Galima nurodyti paieškos tekstą ir būseną.

**Užklausa**

```http
GET /api/parks/1/turbines/2/faults?page=1&pageSize=10&priority=high HTTP/1.1
Host: localhost:5070
Authorization: Bearer <JWT>
```

**Atsakymas HTTP 200**

```json
{
  "items": [
    {
      "title": "Generatorius kaista",
      "description": "Kyla temperatūra.",
      "priority": "high",
      "status": "new",
      "id": 3,
      "parkId": 1,
      "turbineId": 2,
      "reportedAt": "2026-12-10T09:00:00Z",
      "links": {
        "self": {
          "href": "/api/parks/1/turbines/2/faults/3"
        },
        "turbine": {
          "href": "/api/parks/1/turbines/2"
        },
        "park": {
          "href": "/api/parks/1"
        }
      }
    }
  ],
  "page": 1,
  "pageSize": 10,
  "total": 1,
  "totalPages": 1,
  "links": {
    "self": {
      "href": "/api/parks/1/turbines/2/faults?page=1&pageSize=10&priority=high"
    }
  }
}
```

**Galimi klaidų kodai**

- `400` Netinkami duomenys arba parametrai
- `401` Neteisingi prisijungimo duomenys arba negaliojantis žetonas
- `403` Trūksta teisių
- `404` Išteklius nerastas

<a id="op18"></a>

## 18. Sukurti gedimą

Parko narys arba administratorius. Techniko užregistruotas gedimas automatiškai priskiriamas jam.

**Užklausa**

```http
POST /api/parks/1/turbines/2/faults HTTP/1.1
Host: localhost:5070
Authorization: Bearer <JWT>
Content-Type: application/json

{
  "title": "Generatorius kaista",
  "description": "Kyla temperatūra.",
  "priority": "high",
  "status": "new"
}
```

**Atsakymas HTTP 201**

```json
{
  "title": "Generatorius kaista",
  "description": "Kyla temperatūra.",
  "priority": "high",
  "status": "new",
  "id": 3,
  "parkId": 1,
  "turbineId": 2,
  "reportedAt": "2026-12-10T09:00:00Z",
  "links": {
    "self": {
      "href": "/api/parks/1/turbines/2/faults/3"
    },
    "turbine": {
      "href": "/api/parks/1/turbines/2"
    },
    "park": {
      "href": "/api/parks/1"
    }
  }
}
```

**Galimi klaidų kodai**

- `400` Netinkami duomenys arba parametrai
- `401` Neteisingi prisijungimo duomenys arba negaliojantis žetonas
- `403` Trūksta teisių
- `404` Išteklius nerastas
- `415` Nepalaikomas užklausos turinio tipas

<a id="op19"></a>

## 19. Gauti gedimą

Parko narys arba administratorius. Tikrinamas visas kelias iki įrašo.

**Užklausa**

```http
GET /api/parks/1/turbines/2/faults/3 HTTP/1.1
Host: localhost:5070
Authorization: Bearer <JWT>
```

**Atsakymas HTTP 200**

```json
{
  "title": "Generatorius kaista",
  "description": "Kyla temperatūra.",
  "priority": "high",
  "status": "new",
  "id": 3,
  "parkId": 1,
  "turbineId": 2,
  "reportedAt": "2026-12-10T09:00:00Z",
  "links": {
    "self": {
      "href": "/api/parks/1/turbines/2/faults/3"
    },
    "turbine": {
      "href": "/api/parks/1/turbines/2"
    },
    "park": {
      "href": "/api/parks/1"
    }
  }
}
```

**Galimi klaidų kodai**

- `401` Neteisingi prisijungimo duomenys arba negaliojantis žetonas
- `403` Trūksta teisių
- `404` Išteklius nerastas

<a id="op20"></a>

## 20. Atnaujinti gedimą

Administratorius, parko valdytojas arba šiam gedimui paskirtas technikas.

**Užklausa**

```http
PUT /api/parks/1/turbines/2/faults/3 HTTP/1.1
Host: localhost:5070
Authorization: Bearer <JWT>
Content-Type: application/json

{
  "title": "Generatorius kaista",
  "description": "Kyla temperatūra.",
  "priority": "high",
  "status": "in_progress"
}
```

**Atsakymas HTTP 200**

```json
{
  "title": "Generatorius kaista",
  "description": "Kyla temperatūra.",
  "priority": "high",
  "status": "in_progress",
  "id": 3,
  "parkId": 1,
  "turbineId": 2,
  "reportedAt": "2026-12-10T09:00:00Z",
  "links": {
    "self": {
      "href": "/api/parks/1/turbines/2/faults/3"
    },
    "turbine": {
      "href": "/api/parks/1/turbines/2"
    },
    "park": {
      "href": "/api/parks/1"
    }
  }
}
```

**Galimi klaidų kodai**

- `400` Netinkami duomenys arba parametrai
- `401` Neteisingi prisijungimo duomenys arba negaliojantis žetonas
- `403` Trūksta teisių
- `404` Išteklius nerastas
- `415` Nepalaikomas užklausos turinio tipas

<a id="op21"></a>

## 21. Pašalinti gedimą

Administratorius arba šio parko valdytojas.

**Užklausa**

```http
DELETE /api/parks/1/turbines/2/faults/3 HTTP/1.1
Host: localhost:5070
Authorization: Bearer <JWT>
```

**Atsakymas HTTP 204** · be kūno

**Galimi klaidų kodai**

- `401` Neteisingi prisijungimo duomenys arba negaliojantis žetonas
- `403` Trūksta teisių
- `404` Išteklius nerastas

<a id="op22"></a>

## 22. Gauti parko suvestinę

Parko narys arba administratorius. Aktyvūs gedimai yra nauji arba vykdomi. Kritinių gedimų skaičius apima tik aktyvius įrašus.

**Užklausa**

```http
GET /api/parks/1/summary HTTP/1.1
Host: localhost:5070
Authorization: Bearer <JWT>
```

**Atsakymas HTTP 200**

```json
{
  "parkId": 1,
  "parkName": "Šilutės parkas",
  "totalTurbines": 2,
  "operatingTurbines": 1,
  "totalFaults": 4,
  "activeFaults": 1,
  "criticalFaults": 0
}
```

**Galimi klaidų kodai**

- `401` Neteisingi prisijungimo duomenys arba negaliojantis žetonas
- `403` Trūksta teisių
- `404` Išteklius nerastas

<a id="op23"></a>

## 23. Sužinoti, kas atsakingas

Parko narys arba administratorius. Jei technikas nepaskirtas, grąžinamas tuščias JSON objektas.

**Užklausa**

```http
GET /api/parks/1/turbines/2/faults/3/assignment HTTP/1.1
Host: localhost:5070
Authorization: Bearer <JWT>
```

**Atsakymas HTTP 200**

```json
{
  "technicianUserId": 7
}
```

**Galimi klaidų kodai**

- `401` Neteisingi prisijungimo duomenys arba negaliojantis žetonas
- `403` Trūksta teisių
- `404` Išteklius nerastas

<a id="op24"></a>

## 24. Paskirti techniką

Valdytojas arba administratorius. Technikas turi būti aktyvus ir priklausyti pasirinktam parkui.

**Užklausa**

```http
PUT /api/parks/1/turbines/2/faults/3/assignment HTTP/1.1
Host: localhost:5070
Authorization: Bearer <JWT>
Content-Type: application/json

{
  "technicianUserId": 7
}
```

**Atsakymas HTTP 200**

```json
{
  "faultId": 3,
  "technicianUserId": 7
}
```

**Galimi klaidų kodai**

- `400` Netinkami duomenys arba parametrai
- `401` Neteisingi prisijungimo duomenys arba negaliojantis žetonas
- `403` Trūksta teisių
- `404` Išteklius nerastas
- `409` Duomenų konfliktas
- `415` Nepalaikomas užklausos turinio tipas

<a id="op25"></a>

## 25. Atrinkti parko technikus

Valdytojui arba administratoriui pateikiami tik aktyvūs parko technikai.

**Užklausa**

```http
GET /api/parks/1/technicians HTTP/1.1
Host: localhost:5070
Authorization: Bearer <JWT>
```

**Atsakymas HTTP 200**

```json
[
  {
    "id": 7,
    "email": "ieva@example.org",
    "displayName": "Ieva Vėja",
    "role": "technician",
    "isActive": true
  }
]
```

**Galimi klaidų kodai**

- `401` Neteisingi prisijungimo duomenys arba negaliojantis žetonas
- `403` Trūksta teisių
- `404` Išteklius nerastas

<a id="op26"></a>

## 26. Peržiūrėti naudotojus

Tik administratorius. Sąraše pateikiami paskyrų duomenys ir vaidmenys.

**Užklausa**

```http
GET /api/users HTTP/1.1
Host: localhost:5070
Authorization: Bearer <JWT>
```

**Atsakymas HTTP 200**

```json
[
  {
    "id": 7,
    "email": "ieva@example.org",
    "displayName": "Ieva Vėja",
    "role": "technician",
    "isActive": true
  }
]
```

**Galimi klaidų kodai**

- `401` Neteisingi prisijungimo duomenys arba negaliojantis žetonas
- `403` Trūksta teisių

<a id="op27"></a>

## 27. Pakeisti vaidmenį

Tik administratorius. Paskutiniam administratoriui negalima panaikinti šio vaidmens.

**Užklausa**

```http
PUT /api/users/7/role HTTP/1.1
Host: localhost:5070
Authorization: Bearer <JWT>
Content-Type: application/json

{
  "role": "manager"
}
```

**Atsakymas HTTP 200**

```json
{
  "id": 7,
  "email": "ieva@example.org",
  "role": "manager"
}
```

**Galimi klaidų kodai**

- `400` Netinkami duomenys arba parametrai
- `401` Neteisingi prisijungimo duomenys arba negaliojantis žetonas
- `403` Trūksta teisių
- `404` Išteklius nerastas
- `409` Duomenų konfliktas
- `415` Nepalaikomas užklausos turinio tipas

<a id="op28"></a>

## 28. Peržiūrėti parko narius

Tik administratorius. Grąžinami pasirinktam parkui priskirti naudotojai.

**Užklausa**

```http
GET /api/parks/1/members HTTP/1.1
Host: localhost:5070
Authorization: Bearer <JWT>
```

**Atsakymas HTTP 200**

```json
[
  {
    "userId": 7,
    "email": "ieva@example.org",
    "displayName": "Ieva Vėja",
    "role": "technician"
  }
]
```

**Galimi klaidų kodai**

- `401` Neteisingi prisijungimo duomenys arba negaliojantis žetonas
- `403` Trūksta teisių
- `404` Išteklius nerastas

<a id="op29"></a>

## 29. Suteikti prieigą prie parko

Tik administratorius. Neaktyvi paskyra arba jau esanti narystė sukelia konfliktą.

**Užklausa**

```http
POST /api/parks/1/members HTTP/1.1
Host: localhost:5070
Authorization: Bearer <JWT>
Content-Type: application/json

{
  "userId": 7
}
```

**Atsakymas HTTP 201**

```json
{
  "id": 12,
  "parkId": 1,
  "userId": 7
}
```

**Galimi klaidų kodai**

- `400` Netinkami duomenys arba parametrai
- `401` Neteisingi prisijungimo duomenys arba negaliojantis žetonas
- `403` Trūksta teisių
- `404` Išteklius nerastas
- `409` Duomenų konfliktas
- `415` Nepalaikomas užklausos turinio tipas

<a id="op30"></a>

## 30. Panaikinti narystę

Tik administratorius. Paskyra išlieka, pašalinama jos narystė nurodytame parke.

**Užklausa**

```http
DELETE /api/parks/1/members/7 HTTP/1.1
Host: localhost:5070
Authorization: Bearer <JWT>
```

**Atsakymas HTTP 204** · be kūno

**Galimi klaidų kodai**

- `401` Neteisingi prisijungimo duomenys arba negaliojantis žetonas
- `403` Trūksta teisių
- `404` Išteklius nerastas
