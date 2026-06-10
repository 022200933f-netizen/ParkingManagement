# Politicas de reservas

Politicas principales:

- Una reserva requiere placa del vehiculo, espacio, fecha y rango horario.
- No se permiten reservas con hora de inicio mayor o igual a la hora de fin.
- No se permiten reservas que se solapen con una reserva existente del mismo espacio.
- La disponibilidad debe consultarse antes de crear una reserva.
- La reserva puede rechazarse si el espacio no existe o no esta disponible.

Para disponibilidad actual, el asistente debe consultar la API del sistema.
