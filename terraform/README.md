# Terraform local para Parking Management System

Esta carpeta contiene una configuracion sencilla de Terraform para administrar infraestructura local basada en Docker. No usa AWS, Azure, GCP ni ningun proveedor cloud.

## Recursos incluidos

Por defecto Terraform crea:

- Prometheus con la imagen `prom/prometheus`.
- Grafana con la imagen `grafana/grafana`.
- Una red Docker local para observabilidad.
- Un volumen persistente para Grafana.

Tambien se incluyen recursos opcionales para RabbitMQ y MySQL, desactivados por defecto para no interferir con los servicios ya administrados por `docker-compose.yml`.

## Importante sobre Docker Compose

El proyecto ya tiene servicios definidos en `docker-compose.yml` usando puertos como `9090` para Prometheus y `3000` para Grafana. Si esos contenedores estan levantados, Terraform no podra usar los mismos puertos al mismo tiempo.

Opciones recomendadas:

1. Usar Docker Compose para la ejecucion normal del sistema.
2. Usar Terraform como demostracion academica de IaC levantando la capa de observabilidad por separado.
3. Cambiar los puertos con variables si se desea ejecutar ambos entornos al mismo tiempo.

Ejemplo:

```powershell
terraform apply -var="prometheus_host_port=19090" -var="grafana_host_port=13000"
```

## Conexion con la API del Docker Compose

El archivo `../prometheus.yml` apunta al target `api:8080`, que corresponde al nombre del servicio de la API dentro de Docker Compose.

Si quieres que el Prometheus creado por Terraform pueda resolver ese servicio, conectalo tambien a la red de Docker Compose:

```powershell
terraform apply -var="compose_network_name=parkingmanagement-master_default"
```

Puedes confirmar el nombre real de la red con:

```powershell
docker network ls
```

## Comandos de uso

Ejecutar desde esta carpeta:

```powershell
cd terraform
terraform init
terraform plan
terraform apply
```

Para destruir los recursos creados:

```powershell
terraform destroy
```

## Variables principales

- `prometheus_container_name`: nombre del contenedor de Prometheus.
- `grafana_container_name`: nombre del contenedor de Grafana.
- `prometheus_host_port`: puerto local para Prometheus.
- `grafana_host_port`: puerto local para Grafana.
- `prometheus_image_version`: version de la imagen de Prometheus.
- `grafana_image_version`: version de la imagen de Grafana.
- `enable_rabbitmq`: crea RabbitMQ si se establece en `true`.
- `enable_mysql`: crea MySQL si se establece en `true`.

Ejemplo habilitando RabbitMQ y MySQL:

```powershell
terraform apply -var="enable_rabbitmq=true" -var="enable_mysql=true"
```

## Accesos

Despues de `terraform apply`, Terraform mostrara outputs como:

- URL de Grafana.
- URL de Prometheus.
- Nombres de contenedores creados.

Credenciales iniciales de Grafana:

```text
usuario: admin
password: admin
```

Dentro de Grafana, agrega Prometheus como Data Source usando:

```text
http://prometheus:9090
```

No uses `localhost` dentro de Grafana, porque `localhost` apunta al propio contenedor de Grafana.
