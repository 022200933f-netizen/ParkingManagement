output "grafana_url" {
  description = "URL local para acceder a Grafana."
  value       = "http://localhost:${var.grafana_host_port}"
}

output "prometheus_url" {
  description = "URL local para acceder a Prometheus."
  value       = "http://localhost:${var.prometheus_host_port}"
}

output "prometheus_container_name" {
  description = "Nombre del contenedor de Prometheus creado por Terraform."
  value       = docker_container.prometheus.name
}

output "grafana_container_name" {
  description = "Nombre del contenedor de Grafana creado por Terraform."
  value       = docker_container.grafana.name
}

output "rabbitmq_container_name" {
  description = "Nombre del contenedor de RabbitMQ si fue habilitado."
  value       = var.enable_rabbitmq ? docker_container.rabbitmq[0].name : "rabbitmq no habilitado"
}

output "mysql_container_name" {
  description = "Nombre del contenedor de MySQL si fue habilitado."
  value       = var.enable_mysql ? docker_container.mysql[0].name : "mysql no habilitado"
}

output "grafana_prometheus_datasource_url" {
  description = "URL que debe configurarse como Data Source de Prometheus dentro de Grafana."
  value       = "http://prometheus:9090"
}
