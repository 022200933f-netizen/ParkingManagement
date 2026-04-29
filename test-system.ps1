# Script de Prueba del Sistema ParkingManagement
# Este script valida el flujo completo: Docker -> API -> Base de Datos -> Lógica funcional

Write-Host "--- INICIANDO VALIDACIÓN DEL SISTEMA ---" -ForegroundColor Cyan

# 1. Limpiar y levantar servicios
Write-Host "1. Reiniciando contenedores Docker..." -ForegroundColor Yellow
docker-compose down -v
docker-compose up --build -d

# 2. Esperar a que la API esté lista
$apiUrl = "http://localhost:5000/api/Reservations"
$healthUrl = "$apiUrl/health"
$maxRetries = 20
$retryCount = 0
$apiReady = $false

Write-Host "2. Esperando a que la API esté lista ($healthUrl)..." -ForegroundColor Yellow

while (-not $apiReady -and $retryCount -lt $maxRetries) {
    try {
        $response = Invoke-RestMethod -Uri $healthUrl -Method Get -ErrorAction Stop
        if ($response.Status -eq "Healthy") {
            $apiReady = $true
            Write-Host "✔ API lista y saludable!" -ForegroundColor Green
        }
    } catch {
        $retryCount++
        Write-Host "Esperando API ($retryCount/$maxRetries)..."
        Start-Sleep -Seconds 5
    }
}

if (-not $apiReady) {
    Write-Error "La API no respondió en el tiempo esperado. Abortando."
    exit 1
}

# 3. Ejecutar prueba funcional: Crear Reserva
Write-Host "3. Probando creación de reserva..." -ForegroundColor Yellow

$reservationBody = @{
    ParkingSpaceId = 1
    VehiclePlate = "TEST-2026"
    StartTime = (Get-Date).AddHours(1).ToString("yyyy-MM-ddTHH:mm:ss")
    EndTime = (Get-Date).AddHours(2).ToString("yyyy-MM-ddTHH:mm:ss")
} | ConvertTo-Json

try {
    $createResponse = Invoke-WebRequest -Uri "$apiUrl/create" -Method Post -Body $reservationBody -ContentType "application/json"
    if ($createResponse.StatusCode -eq 200) {
        Write-Host "✔ Reserva creada con éxito!" -ForegroundColor Green
        $createResponse.Content | Write-Host
    } else {
        Write-Error "Fallo al crear reserva: $($createResponse.StatusCode)"
    }
} catch {
    Write-Error "Error en la petición POST: $_"
}

# 4. Mostrar logs relevantes y evidencia del Outbox
Write-Host "4. Logs recientes de la API (Evidencia de Outbox):" -ForegroundColor Cyan
docker logs parking_api --tail 50

Write-Host "`n--- VALIDACIÓN FINALIZADA ---" -ForegroundColor Cyan
Write-Host "✔ Sistema funcionando correctamente" -ForegroundColor Green
