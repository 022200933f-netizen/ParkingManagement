# Asistente Virtual Inteligente

Este modulo integra n8n como orquestador del asistente virtual del sistema Parking Management.

El objetivo es responder preguntas del dominio del parqueadero usando:

- RAG con documentos locales en `assistant/rag`.
- Gemini AI para generar respuestas naturales.
- Endpoints REST existentes de la API para consultas dinamicas.

No modifica la arquitectura de la API ni su logica de negocio.

## Archivo .env

Copia el archivo de ejemplo en la raíz del proyecto:

```powershell
Copy-Item assistant\.env.example .env
```

Edita `.env` y reemplaza los valores:

```env
GEMINI_API_KEY=tu_api_key_de_gemini
N8N_ENCRYPTION_KEY=una_clave_larga_aleatoria_para_n8n
```

Docker Compose leerá automáticamente este `.env`.

## Workflow predefinido

El archivo `assistant/workflows/parking-assistant-workflow.json` contiene un workflow listo para importar en n8n:

1. Abre `http://localhost:5678` en el navegador.
2. Ve a **Workflows** → **Import from File**.
3. Selecciona `assistant/workflows/parking-assistant-workflow.json`.
4. Activa el workflow con el toggle.

El workflow incluye:

- **Webhook** en `POST /webhook/parking-assistant`.
- **Code node** que lee los documentos RAG desde `/files/rag`.
- **HTTP Request** a Gemini AI con el contexto completo.
- **Respond to Webhook** devolviendo `{ "success": true, "response": "..." }`.

## Servicio n8n

El servicio se levanta desde `docker-compose.yml`:

```powershell
docker compose up -d n8n
```

Interfaz web:

```text
http://localhost:5678
```

Dentro del contenedor n8n:

- Documentos RAG: `/files/rag`
- API ParkingManagement: `http://api:8080`

## Variables requeridas

Define estas variables antes de levantar Docker Compose:

```powershell
$env:GEMINI_API_KEY="tu_api_key_de_gemini"
$env:N8N_ENCRYPTION_KEY="una_clave_larga_para_n8n"
docker compose up -d n8n
```

En Linux/macOS:

```bash
export GEMINI_API_KEY="tu_api_key_de_gemini"
export N8N_ENCRYPTION_KEY="una_clave_larga_para_n8n"
docker compose up -d n8n
```

## Endpoints dinamicos disponibles

Disponibilidad de espacios:

```text
GET http://api:8080/api/ParkingSpaces/available?startTime=2026-06-05T10:00:00Z&endTime=2026-06-05T12:00:00Z
```

Crear reserva:

```text
POST http://api:8080/api/Reservations/create
Content-Type: application/json

{
  "parkingSpaceId": 1,
  "vehiclePlate": "ABC-123",
  "startTime": "2026-06-05T10:00:00Z",
  "endTime": "2026-06-05T12:00:00Z"
}
```

## Flujo recomendado en n8n

1. Crear un workflow con un nodo **Chat Trigger** o **Webhook**.
2. Agregar un nodo de clasificacion de intencion.
3. Si la pregunta es estatica, leer los documentos en `/files/rag` y enviarlos como contexto a Gemini.
4. Si la pregunta es dinamica, llamar a la API con un nodo **HTTP Request**.
5. Enviar a Gemini:
   - pregunta del usuario;
   - contexto RAG recuperado;
   - resultado de la API si aplica;
   - instrucciones para responder solo sobre el dominio del parqueadero.

## Probar el webhook

Con el workflow activo, prueba desde PowerShell:

```powershell
$body = @{ message = "¿Cuál es la tarifa por hora?" } | ConvertTo-Json
Invoke-RestMethod -Uri "http://localhost:5678/webhook/parking-assistant" `
  -Method Post -Body $body -ContentType "application/json"
```

Respuesta esperada:

```json
{
  "success": true,
  "response": "La tarifa por hora es de S/ 5.00.",
  "source": "rag+gemini"
}
```

## Prompt base recomendado

```text
Eres el asistente virtual del sistema Parking Management.
Responde solo consultas relacionadas con tarifas, horarios, reglamento,
metodos de pago, politicas de reservas, disponibilidad de espacios e
informacion general del servicio.

Si la pregunta no pertenece al dominio del parqueadero, responde de forma breve:
"Solo puedo ayudarte con informacion del sistema de parqueadero."

Usa el siguiente contexto como fuente principal:
{{rag_context}}

Si existe informacion dinamica desde la API, usala para complementar:
{{api_result}}

Pregunta del usuario:
{{user_message}}
```

## Consultas estaticas vs dinamicas

Estaticas con RAG:

- tarifas;
- horarios;
- reglamento;
- metodos de pago;
- politicas de reservas;
- informacion general.

Dinamicas con API:

- disponibilidad de espacios;
- creacion o validacion de reservas, si el flujo lo permite;
- estado basico de la API.
