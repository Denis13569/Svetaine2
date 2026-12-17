#!/usr/bin/env bash
set -euo pipefail
BASE="http://localhost:5070"
OUT="$(mktemp)"
trap 'rm -f "$OUT"' EXIT

call() {
  local wanted="$1" verb="$2" path="$3" token="${4:-}" payload="${5:-}" code
  local args=(-sS -o "$OUT" -w "%{http_code}" -X "$verb" "$BASE$path")
  if [[ -n "$token" ]]; then args+=(-H "Authorization: Bearer $token"); fi
  if [[ -n "$payload" ]]; then args+=(-H "Content-Type: application/json" --data "$payload"); fi
  code="$(curl "${args[@]}")"
  if [[ "$code" != "$wanted" ]]; then
    echo "FAILED $verb $path expected $wanted, got $code" >&2
    cat "$OUT" >&2
    exit 1
  fi
  echo "OK $verb $path -> $code"
}

call 401 GET '/api/parks'
call 401 GET '/api/auth/me'
call 200 POST '/api/auth/login' '' '{"email":"admin@windguard.test","password":"TestOnlyPassword2026!"}'
ADMIN="$(jq -r '.accessToken' "$OUT")"
[[ "$ADMIN" != "null" && -n "$ADMIN" ]]
call 200 GET '/api/auth/me' "$ADMIN"
jq -e '.role == "administrator"' "$OUT" >/dev/null
call 200 GET '/api/parks' "$ADMIN"

# Registration is always technician, even if a role is supplied by the client.
call 201 POST '/api/auth/register' '' \
  '{"email":"technician1@windguard.test","displayName":"Technikas Vienas","password":"TechnicianPass2026!","role":"administrator"}'
TECH="$(jq -r '.accessToken' "$OUT")"
TECH_REFRESH="$(jq -r '.refreshToken' "$OUT")"
TECH_ID="$(jq -r '.userId' "$OUT")"
jq -e '.role == "technician"' "$OUT" >/dev/null
call 201 POST '/api/auth/register' '' \
  '{"email":"manager1@windguard.test","displayName":"Valdytojas Vienas","password":"ManagerStrongPass2026!"}'
MANAGER_ID="$(jq -r '.userId' "$OUT")"
OLD_MANAGER="$(jq -r '.accessToken' "$OUT")"
call 201 POST '/api/auth/register' '' \
  '{"email":"outsider@windguard.test","displayName":"Kitas Technikas","password":"OutsiderStrongPass2026!"}'
OUTSIDER="$(jq -r '.accessToken' "$OUT")"

call 200 GET '/api/parks' "$TECH"
jq -e '.total == 0' "$OUT" >/dev/null
call 403 GET '/api/parks/1' "$TECH"
call 403 POST '/api/parks' "$TECH" '{"name":"No","location":"Kaunas","status":"active"}'
call 403 POST '/api/parks/1/members' "$TECH" '{"userId":1}'
call 200 PUT "/api/users/$MANAGER_ID/role" "$ADMIN" '{"role":"manager"}'
call 401 GET '/api/auth/me' "$OLD_MANAGER"
call 200 POST '/api/auth/login' '' \
  '{"email":"manager1@windguard.test","password":"ManagerStrongPass2026!"}'
MANAGER="$(jq -r '.accessToken' "$OUT")"

call 201 POST '/api/parks/1/members' "$ADMIN" "{\"userId\":$MANAGER_ID}"
call 201 POST '/api/parks/1/members' "$ADMIN" "{\"userId\":$TECH_ID}"
call 200 GET '/api/parks' "$MANAGER"
jq -e '.total == 1 and .items[0].id == 1' "$OUT" >/dev/null
call 403 GET '/api/parks/2' "$MANAGER"
call 403 POST '/api/parks' "$MANAGER" '{"name":"Forbidden","location":"Kaunas","status":"active"}'
call 200 GET '/api/parks/1' "$TECH"
call 403 GET '/api/parks/1' "$OUTSIDER"

call 201 POST '/api/parks/1/turbines/1/faults' "$MANAGER" \
  '{"title":"Testinis gedimas L2","description":"Gedimas teisėms išbandyti.","priority":"high","status":"new"}'
FAULT_ID="$(jq -r '.id' "$OUT")"
FAULT_PATH="/api/parks/1/turbines/1/faults/$FAULT_ID"
call 403 PUT "$FAULT_PATH" "$TECH" \
  '{"title":"Testinis gedimas L2","description":"Dar nepriskirtas.","priority":"high","status":"new"}'
call 200 PUT "$FAULT_PATH/assignment" "$MANAGER" "{\"technicianUserId\":$TECH_ID}"
call 200 PUT "$FAULT_PATH" "$TECH" \
  '{"title":"Testinis gedimas L2","description":"Technikas atliko diagnostiką.","priority":"high","status":"in_progress"}'
call 403 PUT "$FAULT_PATH" "$OUTSIDER" \
  '{"title":"Testinis gedimas L2","description":"Bandymas iš svetimo parko.","priority":"high","status":"closed"}'
call 403 DELETE "$FAULT_PATH" "$TECH"
call 204 DELETE "$FAULT_PATH" "$MANAGER"

# Refresh token is rotated: old token cannot issue a second pair.
call 200 POST '/api/auth/refresh' '' "{\"refreshToken\":\"$TECH_REFRESH\"}"
NEW_TECH="$(jq -r '.accessToken' "$OUT")"
call 200 GET '/api/auth/me' "$NEW_TECH"
call 401 POST '/api/auth/refresh' '' "{\"refreshToken\":\"$TECH_REFRESH\"}"
call 401 GET '/api/auth/me' "$NEW_TECH"
call 200 POST '/api/auth/login' '' \
  '{"email":"technician1@windguard.test","password":"TechnicianPass2026!"}'
TECH2="$(jq -r '.accessToken' "$OUT")"
call 204 POST '/api/auth/logout' "$TECH2"
call 401 GET '/api/auth/me' "$TECH2"
echo 'L2 SUCCESS: JWT, roles, park scoping, assigned-fault ownership, refresh rotation and logout.'
