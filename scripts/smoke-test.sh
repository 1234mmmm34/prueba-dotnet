#!/usr/bin/env bash
set -u

BASE_URL="${1:-http://localhost:5000}"
PASSED=0
FAILED=0
STATUS=""
BODY_FILE="$(mktemp)"
trap 'rm -f "$BODY_FILE"' EXIT

call() {
    local method="$1" path="$2" body="${3:-}"
    if [ -n "$body" ]; then
        STATUS=$(curl -s -o "$BODY_FILE" -w '%{http_code}' -X "$method" "$BASE_URL$path" \
            -H 'Content-Type: application/json' -d "$body")
    else
        STATUS=$(curl -s -o "$BODY_FILE" -w '%{http_code}' -X "$method" "$BASE_URL$path")
    fi
}

json() {
    python3 -c "import json,sys; data=json.load(open('$BODY_FILE')); print($1)"
}

check() {
    local description="$1" expected="$2"
    if [ "$STATUS" = "$expected" ]; then
        PASSED=$((PASSED + 1))
        printf '  OK    %-62s %s\n' "$description" "$STATUS"
    else
        FAILED=$((FAILED + 1))
        printf '  FALLA %-62s esperado %s, obtenido %s\n' "$description" "$expected" "$STATUS"
        printf '        %s\n' "$(head -c 300 "$BODY_FILE")"
    fi
}

echo "Probando $BASE_URL"
echo
echo "Consultas"

call GET "/api/reports/properties-summary"
check "Resumen por edificio" 200
PROPERTY_ID=$(json "data[0]['propertyId']")

call GET "/api/reports/properties-summary?from=2026-12-31&to=2026-01-01"
check "Resumen con rango de fechas invertido" 400

call GET "/api/reports/technicians-workload"
check "Carga de trabajo por técnico" 200
ACTIVE_TECHNICIAN_ID=$(json "data[0]['technicianId']")
INACTIVE_TECHNICIAN_ID=$(json "min(set(range(1, 50)) - {t['technicianId'] for t in data})")

call GET "/api/properties/$PROPERTY_ID/units"
check "Unidades del edificio con inquilino vigente" 200
UNIT_ID=$(json "[u for u in data['units'] if u['currentTenant']][0]['unitId']")
TENANT_ID=$(json "[u for u in data['units'] if u['currentTenant']][0]['currentTenant']['tenantId']")
OTHER_TENANT_ID=$(json "[u for u in data['units'] if u['currentTenant']][1]['currentTenant']['tenantId']")

call GET "/api/properties/999999/units"
check "Unidades de un edificio inexistente" 404

call GET "/api/tenants/$TENANT_ID/history"
check "Historial del inquilino" 200

call GET "/api/tenants/999999/history"
check "Historial de un inquilino inexistente" 404

call GET "/api/maintenance-requests?status=Abierta&propertyId=$PROPERTY_ID&page=1&pageSize=5"
check "Listado paginado con filtros" 200

call GET "/api/maintenance-requests?pageSize=500"
check "Listado con pageSize fuera de rango" 400

echo
echo "Creación de solicitudes (reglas 1 y 2)"

call POST "/api/maintenance-requests" "{\"unitId\": $UNIT_ID, \"tenantId\": $OTHER_TENANT_ID, \"category\": \"Plomería\", \"priority\": \"Alta\", \"description\": \"Prueba de inquilino sin contrato\"}"
check "Inquilino sin contrato vigente en la unidad" 409

call POST "/api/maintenance-requests" "{\"unitId\": $UNIT_ID, \"tenantId\": $TENANT_ID, \"category\": \"Carpintería\", \"priority\": \"Alta\", \"description\": \"Categoría inválida\"}"
check "Categoría inválida" 400

call POST "/api/maintenance-requests" "{\"unitId\": 999999, \"tenantId\": $TENANT_ID, \"category\": \"General\", \"priority\": \"Alta\", \"description\": \"Unidad inexistente\"}"
check "Unidad inexistente" 404

call POST "/api/maintenance-requests" "{\"unitId\": $UNIT_ID, \"tenantId\": $TENANT_ID, \"category\": \"Plomería\", \"priority\": \"Alta\", \"description\": \"Fuga en el baño principal\"}"
check "Solicitud válida" 201
REQUEST_ID=$(json "data['id']")

echo
echo "Cambios de estado (reglas 3, 4 y 5) sobre la solicitud $REQUEST_ID"

call PATCH "/api/maintenance-requests/$REQUEST_ID/status" '{"status": "Cerrada"}'
check "Abierta -> Cerrada (transición inválida)" 409

call PATCH "/api/maintenance-requests/$REQUEST_ID/status" '{"status": "Asignada"}'
check "Asignada sin technicianId" 400

call PATCH "/api/maintenance-requests/$REQUEST_ID/status" "{\"status\": \"Asignada\", \"technicianId\": $INACTIVE_TECHNICIAN_ID}"
check "Asignada con técnico inactivo" 409

call PATCH "/api/maintenance-requests/$REQUEST_ID/status" "{\"status\": \"Asignada\", \"technicianId\": $ACTIVE_TECHNICIAN_ID}"
check "Abierta -> Asignada con técnico activo" 200

call PATCH "/api/maintenance-requests/$REQUEST_ID/status" '{"status": "EnProgreso"}'
check "Asignada -> EnProgreso" 200

call PATCH "/api/maintenance-requests/$REQUEST_ID/status" '{"status": "Cerrada"}'
check "EnProgreso -> Cerrada sin visitas" 409

echo
echo "Visitas (regla 6)"

NOW=$(date -u -d "+1 minute" +%Y-%m-%dT%H:%M:%SZ)

call POST "/api/maintenance-requests/$REQUEST_ID/visits" "{\"visitDate\": \"$NOW\", \"notes\": \"Costo negativo\", \"cost\": -10}"
check "Visita con costo negativo" 400

call POST "/api/maintenance-requests/$REQUEST_ID/visits" "{\"visitDate\": \"2020-01-01T00:00:00Z\", \"notes\": \"Antes de la solicitud\", \"cost\": 100}"
check "Visita anterior a la creación de la solicitud" 409

call POST "/api/maintenance-requests/$REQUEST_ID/visits" "{\"visitDate\": \"$NOW\", \"notes\": \"Cambio de empaque\", \"cost\": 450}"
check "Visita válida" 201

call PATCH "/api/maintenance-requests/$REQUEST_ID/status" '{"status": "Cerrada"}'
check "EnProgreso -> Cerrada con visitas" 200
CLOSED_AT=$(json "data['closedAt']")
echo "        closedAt = $CLOSED_AT"

call POST "/api/maintenance-requests/$REQUEST_ID/visits" "{\"visitDate\": \"$NOW\", \"notes\": \"Visita tardía\", \"cost\": 100}"
check "Visita sobre una solicitud cerrada" 409

call PATCH "/api/maintenance-requests/$REQUEST_ID/status" '{"status": "Cancelada"}'
check "Cerrada -> Cancelada (transición inválida)" 409

call GET "/api/maintenance-requests/$REQUEST_ID"
check "Detalle de la solicitud con sus visitas" 200

echo
echo "Resultado: $PASSED correctas, $FAILED fallidas"
[ "$FAILED" -eq 0 ]
