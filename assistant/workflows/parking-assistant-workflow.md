# Workflow n8n recomendado

Este archivo describe el flujo sugerido para construir el asistente en n8n.

## Objetivo

Responder consultas del dominio del parqueadero usando Gemini, RAG local y endpoints REST existentes.

## Nodos sugeridos

1. **Webhook** o **Chat Trigger**
   - Recibe el mensaje del usuario.

2. **Code: Clasificar intencion**
   - Detecta si la consulta es estatica o dinamica.
   - Intenciones sugeridas:
     - `static_rag`: tarifas, horarios, reglamento, pagos, politicas, informacion general.
     - `availability`: disponibilidad de espacios.
     - `reservation`: creacion o validacion de reserva.
     - `out_of_scope`: consultas fuera del dominio.

3. **Read Binary Files / Read Files**
   - Lee documentos desde `/files/rag`.
   - Para una primera version, se puede leer todo el contenido Markdown como contexto.
   - Para una version avanzada, dividir documentos en chunks y recuperar solo los mas relevantes.

4. **HTTP Request: Disponibilidad**
   - Solo para intencion `availability`.
   - Metodo: `GET`
   - URL:

```text
{{$env.PARKING_API_BASE_URL}}/api/ParkingSpaces/available
```

   - Query params:
     - `startTime`
     - `endTime`

5. **HTTP Request: Gemini**
   - Metodo: `POST`
   - URL:

```text
https://generativelanguage.googleapis.com/v1beta/models/gemini-1.5-flash:generateContent?key={{$env.GEMINI_API_KEY}}
```

   - Body JSON recomendado:

```json
{
  "contents": [
    {
      "parts": [
        {
          "text": "Eres el asistente virtual del sistema Parking Management. Responde solo sobre tarifas, horarios, reglamento, metodos de pago, politicas de reservas, disponibilidad de espacios e informacion general. Contexto RAG: {{rag_context}} Resultado API: {{api_result}} Pregunta: {{user_message}}"
        }
      ]
    }
  ]
}
```

6. **Respond to Webhook**
   - Devuelve la respuesta generada por Gemini.

## Reglas de dominio

- No responder consultas academicas, politicas, medicas, financieras ni ajenas al parqueadero.
- Si falta informacion para una consulta dinamica, pedir fecha y rango horario.
- Para disponibilidad real, siempre usar la API.
- Para tarifas, horarios, pagos, reglamento y politicas, usar documentos RAG.
