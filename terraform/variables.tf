variable "network_name" {
  description = "Nombre de la red Docker administrada por Terraform."
  type        = string
  default     = "parking_terraform_observability"
}

variable "compose_network_name" {
  description = "Nombre de una red Docker Compose existente para conectar Prometheus con la API. Dejar vacio si no se usara."
  type        = string
  default     = ""
}

variable "prometheus_image" {
  description = "Imagen Docker oficial de Prometheus."
  type        = string
  default     = "prom/prometheus"
}

variable "prometheus_image_version" {
  description = "Version de la imagen de Prometheus."
  type        = string
  default     = "latest"
}

variable "prometheus_container_name" {
  description = "Nombre del contenedor de Prometheus administrado por Terraform."
  type        = string
  default     = "terraform_parking_prometheus"
}

variable "prometheus_host_port" {
  description = "Puerto local expuesto para Prometheus."
  type        = number
  default     = 9090
}

variable "grafana_image" {
  description = "Imagen Docker oficial de Grafana."
  type        = string
  default     = "grafana/grafana"
}

variable "grafana_image_version" {
  description = "Version de la imagen de Grafana."
  type        = string
  default     = "latest"
}

variable "grafana_container_name" {
  description = "Nombre del contenedor de Grafana administrado por Terraform."
  type        = string
  default     = "terraform_parking_grafana"
}

variable "grafana_host_port" {
  description = "Puerto local expuesto para Grafana."
  type        = number
  default     = 3000
}

variable "grafana_volume_name" {
  description = "Nombre del volumen persistente de Grafana."
  type        = string
  default     = "terraform_parking_grafana_data"
}

variable "enable_rabbitmq" {
  description = "Permite administrar RabbitMQ desde Terraform. Por defecto esta desactivado para no interferir con Docker Compose."
  type        = bool
  default     = false
}

variable "rabbitmq_image" {
  description = "Imagen Docker oficial de RabbitMQ."
  type        = string
  default     = "rabbitmq"
}

variable "rabbitmq_image_version" {
  description = "Version de la imagen de RabbitMQ."
  type        = string
  default     = "3-management"
}

variable "rabbitmq_container_name" {
  description = "Nombre del contenedor de RabbitMQ administrado por Terraform."
  type        = string
  default     = "terraform_parking_rabbitmq"
}

variable "rabbitmq_port" {
  description = "Puerto AMQP local expuesto para RabbitMQ."
  type        = number
  default     = 5672
}

variable "rabbitmq_management_port" {
  description = "Puerto local expuesto para la consola web de RabbitMQ."
  type        = number
  default     = 15672
}

variable "rabbitmq_user" {
  description = "Usuario inicial de RabbitMQ."
  type        = string
  default     = "admin"
}

variable "rabbitmq_password" {
  description = "Password inicial de RabbitMQ."
  type        = string
  default     = "admin"
  sensitive   = true
}

variable "enable_mysql" {
  description = "Permite administrar MySQL desde Terraform. Por defecto esta desactivado para no interferir con Docker Compose."
  type        = bool
  default     = false
}

variable "mysql_image" {
  description = "Imagen Docker oficial de MySQL."
  type        = string
  default     = "mysql"
}

variable "mysql_image_version" {
  description = "Version de la imagen de MySQL."
  type        = string
  default     = "8"
}

variable "mysql_container_name" {
  description = "Nombre del contenedor de MySQL administrado por Terraform."
  type        = string
  default     = "terraform_parking_mysql"
}

variable "mysql_host_port" {
  description = "Puerto local expuesto para MySQL."
  type        = number
  default     = 3306
}

variable "mysql_database" {
  description = "Base de datos inicial de MySQL."
  type        = string
  default     = "ParkingDb"
}

variable "mysql_root_password" {
  description = "Password root inicial de MySQL."
  type        = string
  default     = "root"
  sensitive   = true
}

variable "mysql_volume_name" {
  description = "Nombre del volumen persistente de MySQL."
  type        = string
  default     = "terraform_parking_mysql_data"
}
