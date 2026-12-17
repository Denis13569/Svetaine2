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

call 200 GET '/health'
jq -e '.status == "healthy"' "$response" >/dev/null
call 200 GET '/swagger/v1/swagger.json'
jq -e '.paths["/api/parks"] != null' "$response" >/dev/null

call 200 GET '/api/parks?page=1&pageSize=2'
jq -e '.total >= 5 and (.items | length) == 2 and .links.next.href != null' "$response" >/dev/null
call 400 GET '/api/parks?page=0'
call 400 GET '/api/parks?pageSize=101'
call 400 GET '/api/parks?page=2147483647&pageSize=100'
call 404 GET '/api/parks/999999'
call 400 POST '/api/parks' '{"name":"   ","location":"Kaunas","status":"active"}'
call 400 POST '/api/parks' '{"name":"Klaidinga būsena","location":"Kaunas","status":"unknown"}'

call 201 POST '/api/parks' '{"name":"L1 CI parkas","location":"Kaunas","description":"Automatinis testavimas","status":"active"}'
PARK="$(jq -r '.id' "$response")"
jq -e '.links.turbines.href != null' "$response" >/dev/null
call 200 GET '/api/parks?search=L1&page=1&pageSize=1'
jq -e '.links.self.href | contains("search=L1")' "$response" >/dev/null
call 200 GET "/api/parks/$PARK"
call 200 PUT "/api/parks/$PARK" '{"name":"L1 CI pakeistas","location":"Kaunas","status":"active"}'

call 201 POST "/api/parks/$PARK/turbines" '{"name":"CI-WT1","manufacturer":"Vestas","model":"V126","ratedPowerKw":3450,"status":"operating"}'
TURBINE="$(jq -r '.id' "$response")"
jq -e '.links.faults.href != null' "$response" >/dev/null
call 409 POST "/api/parks/$PARK/turbines" '{"name":"CI-WT1","manufacturer":"Vestas","model":"V126","ratedPowerKw":3450,"status":"operating"}'
call 409 DELETE "/api/parks/$PARK"
call 200 GET "/api/parks/$PARK/turbines?search=Vestas&status=operating"
jq -e '.total == 1 and (.links.self.href | contains("search=Vestas") and contains("status=operating"))' "$response" >/dev/null
call 200 GET "/api/parks/$PARK/turbines?search=NoMatch"
jq -e '.total == 0' "$response" >/dev/null
call 200 GET "/api/parks/$PARK/turbines/$TURBINE"
call 404 GET "/api/parks/999999/turbines/$TURBINE"
call 200 PUT "/api/parks/$PARK/turbines/$TURBINE" '{"name":"CI-WT1","manufacturer":"Vestas","model":"V126","ratedPowerKw":3450,"status":"maintenance"}'

call 201 POST "/api/parks/$PARK/turbines/$TURBINE/faults" '{"title":"CI gedimo patikra","description":"Automatinis testas su MySQL duomenų baze.","priority":"high","status":"new"}'
FAULT="$(jq -r '.id' "$response")"
call 409 DELETE "/api/parks/$PARK/turbines/$TURBINE"
call 200 GET "/api/parks/$PARK/turbines/$TURBINE/faults?priority=high"
jq -e '.total == 1 and (.links.self.href | contains("priority=high"))' "$response" >/dev/null
call 200 GET "/api/parks/$PARK/turbines/$TURBINE/faults/$FAULT"
call 404 GET "/api/parks/999999/turbines/$TURBINE/faults/$FAULT"
call 400 PUT "/api/parks/$PARK/turbines/$TURBINE/faults/$FAULT" '{"title":"CI gedimo patikra","description":"Blogas prioritetas","priority":"extreme","status":"new"}'
call 200 PUT "/api/parks/$PARK/turbines/$TURBINE/faults/$FAULT" '{"title":"CI gedimo patikra","description":"Atlikti diagnostikos darbai.","priority":"high","status":"in_progress"}'

call 200 GET "/api/parks/$PARK/summary"
jq -e '.totalTurbines == 1 and .activeFaults == 1' "$response" >/dev/null
call 204 DELETE "/api/parks/$PARK/turbines/$TURBINE/faults/$FAULT"
call 204 DELETE "/api/parks/$PARK/turbines/$TURBINE"
call 204 DELETE "/api/parks/$PARK"
call 404 GET "/api/parks/$PARK"
echo 'L1 OK: 15 CRUD/LIST, hierarchija, validacija, OpenAPI, hypermedia ir klaidų atvejai.'
