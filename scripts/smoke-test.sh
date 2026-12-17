#!/usr/bin/env bash
set -euo pipefail
BASE="http://localhost:5070"
response="$(mktemp)"
trap 'rm -f "$response"' EXIT

call() {
  local expected="$1" method="$2" route="$3" payload="${4:-}" actual
  if [[ -n "$payload" ]]; then
    actual="$(curl -sS -o "$response" -w "%{http_code}" -X "$method" "$BASE$route" \
      -H 'Content-Type: application/json' -H "Authorization: Bearer $ACCESS" --data "$payload")"
  else
    actual="$(curl -sS -o "$response" -w "%{http_code}" -X "$method" "$BASE$route" \
      -H "Authorization: Bearer $ACCESS")"
  fi
  if [[ "$actual" != "$expected" ]]; then
    printf 'FAIL %s %s: expected %s, got %s\n' "$method" "$route" "$expected" "$actual" >&2
    cat "$response" >&2
    exit 1
  fi
  printf 'OK %s %s = %s\n' "$method" "$route" "$actual"
}

ACCESS="$(curl -sS "$BASE/api/auth/login" -H 'Content-Type: application/json' \
  -d '{"email":"admin@windguard.test","password":"TestOnlyPassword2026!"}' | jq -r '.accessToken')"
[[ "$ACCESS" != "null" && -n "$ACCESS" ]] || { echo "No administrator token" >&2; exit 1; }

call 200 GET '/api/parks?page=1&pageSize=5'
jq -e '.total >= 5 and (.items | length) == 5' "$response" >/dev/null
call 400 GET '/api/parks?page=0'
call 404 GET '/api/parks/999999'
call 400 POST '/api/parks' '{"name":"","location":""}'
call 201 POST '/api/parks' '{"name":"L1 CI testas","location":"Kaunas","status":"active"}'
PARK="$(jq -r '.id' "$response")"
call 200 GET '/api/parks'
call 200 GET "/api/parks/$PARK"
call 200 PUT "/api/parks/$PARK" '{"name":"L1 CI pakeistas","location":"Kaunas","status":"active"}'
call 201 POST "/api/parks/$PARK/turbines" '{"name":"CI-WT1","manufacturer":"Vestas","model":"V126","ratedPowerKw":3450,"status":"operating"}'
TURBINE="$(jq -r '.id' "$response")"
call 409 DELETE "/api/parks/$PARK"
call 200 GET "/api/parks/$PARK/turbines"
call 200 GET "/api/parks/$PARK/turbines/$TURBINE"
call 200 PUT "/api/parks/$PARK/turbines/$TURBINE" '{"name":"CI-WT1","manufacturer":"Vestas","model":"V126","ratedPowerKw":3450,"status":"maintenance"}'
call 201 POST "/api/parks/$PARK/turbines/$TURBINE/faults" '{"title":"CI gedimas","description":"Patikrinimas po diegimo","priority":"high","status":"new"}'
FAULT="$(jq -r '.id' "$response")"
call 409 DELETE "/api/parks/$PARK/turbines/$TURBINE"
call 200 GET "/api/parks/$PARK/turbines/$TURBINE/faults?page=1&pageSize=10"
call 200 GET "/api/parks/$PARK/turbines/$TURBINE/faults/$FAULT"
call 200 PUT "/api/parks/$PARK/turbines/$TURBINE/faults/$FAULT" '{"title":"CI gedimas","description":"Gedimo būklė atnaujinta","priority":"high","status":"in_progress"}'
call 200 GET "/api/parks/$PARK/summary"
jq -e '.totalTurbines == 1 and .activeFaults == 1' "$response" >/dev/null
call 404 GET "/api/parks/999999/turbines/$TURBINE/faults/$FAULT"
call 204 DELETE "/api/parks/$PARK/turbines/$TURBINE/faults/$FAULT"
call 204 DELETE "/api/parks/$PARK/turbines/$TURBINE"
call 204 DELETE "/api/parks/$PARK"
echo 'L1 CRUD/LIST and HTTP checks passed.'
