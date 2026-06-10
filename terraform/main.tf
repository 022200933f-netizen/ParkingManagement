locals {
  prometheus_config_path = abspath("${path.module}/../prometheus.yml")
}

resource "docker_network" "observability" {
  name = var.network_name
}

resource "docker_image" "prometheus" {
  name         = "${var.prometheus_image}:${var.prometheus_image_version}"
  keep_locally = false
}

resource "docker_container" "prometheus" {
  name    = var.prometheus_container_name
  image   = docker_image.prometheus.image_id
  restart = "unless-stopped"

  ports {
    internal = 9090
    external = var.prometheus_host_port
  }

  volumes {
    host_path      = local.prometheus_config_path
    container_path = "/etc/prometheus/prometheus.yml"
    read_only      = true
  }

  networks_advanced {
    name    = docker_network.observability.name
    aliases = ["prometheus"]
  }

  dynamic "networks_advanced" {
    for_each = var.compose_network_name == "" ? [] : [var.compose_network_name]

    content {
      name = networks_advanced.value
    }
  }
}

resource "docker_image" "grafana" {
  name         = "${var.grafana_image}:${var.grafana_image_version}"
  keep_locally = false
}

resource "docker_volume" "grafana_data" {
  name = var.grafana_volume_name
}

resource "docker_container" "grafana" {
  name    = var.grafana_container_name
  image   = docker_image.grafana.image_id
  restart = "unless-stopped"

  ports {
    internal = 3000
    external = var.grafana_host_port
  }

  volumes {
    volume_name    = docker_volume.grafana_data.name
    container_path = "/var/lib/grafana"
  }

  networks_advanced {
    name    = docker_network.observability.name
    aliases = ["grafana"]
  }
}

resource "docker_image" "rabbitmq" {
  count        = var.enable_rabbitmq ? 1 : 0
  name         = "${var.rabbitmq_image}:${var.rabbitmq_image_version}"
  keep_locally = false
}

resource "docker_container" "rabbitmq" {
  count   = var.enable_rabbitmq ? 1 : 0
  name    = var.rabbitmq_container_name
  image   = docker_image.rabbitmq[0].image_id
  restart = "unless-stopped"

  env = [
    "RABBITMQ_DEFAULT_USER=${var.rabbitmq_user}",
    "RABBITMQ_DEFAULT_PASS=${var.rabbitmq_password}"
  ]

  ports {
    internal = 5672
    external = var.rabbitmq_port
  }

  ports {
    internal = 15672
    external = var.rabbitmq_management_port
  }

  networks_advanced {
    name    = docker_network.observability.name
    aliases = ["rabbitmq"]
  }
}

resource "docker_image" "mysql" {
  count        = var.enable_mysql ? 1 : 0
  name         = "${var.mysql_image}:${var.mysql_image_version}"
  keep_locally = false
}

resource "docker_volume" "mysql_data" {
  count = var.enable_mysql ? 1 : 0
  name  = var.mysql_volume_name
}

resource "docker_container" "mysql" {
  count   = var.enable_mysql ? 1 : 0
  name    = var.mysql_container_name
  image   = docker_image.mysql[0].image_id
  restart = "unless-stopped"

  env = [
    "MYSQL_ROOT_PASSWORD=${var.mysql_root_password}",
    "MYSQL_DATABASE=${var.mysql_database}"
  ]

  ports {
    internal = 3306
    external = var.mysql_host_port
  }

  volumes {
    volume_name    = docker_volume.mysql_data[0].name
    container_path = "/var/lib/mysql"
  }

  networks_advanced {
    name    = docker_network.observability.name
    aliases = ["mysql"]
  }
}
